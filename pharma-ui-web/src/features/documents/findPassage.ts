// The passage comes from the backend's PDF extractor and the page text from pdf.js. They differ in spacing and
// punctuation, and a passage may include headers or cross pages, so only shared runs of letters are compared.
const RUN_LENGTH = 20;

const normalize = (text: string) => text.normalize('NFKD').toLowerCase().replace(/[^\p{L}\p{N}]/gu, '');

export interface PassageMatch {
    page: number;
    /** Page number -> indexes of the text items to highlight. */
    items: Map<number, Set<number>>;
}

// Running headers and footers are part of the passage too; highlighting them would pull the view away from it.
function dropRepeatedLines(pages: string[][]) {
    const pageCount = new Map<string, number>();
    for (const parts of pages) {
        for (const part of new Set(parts)) pageCount.set(part, (pageCount.get(part) ?? 0) + 1);
    }
    const limit = Math.max(2, pages.length / 2);
    // The printed page number differs on every page, so it is matched against the page index instead.
    return pages.map((parts, i) => parts.map(part => pageCount.get(part)! > limit || part === String(i + 1) ? '' : part));
}

function matchPage(parts: string[], passage: string) {
    const text = parts.join('');
    const covered = new Array<boolean>(text.length).fill(false);

    for (let i = 0; i + RUN_LENGTH <= text.length; i++) {
        if (passage.includes(text.slice(i, i + RUN_LENGTH))) covered.fill(true, i, i + RUN_LENGTH);
    }

    const items = new Set<number>();
    let offset = 0;
    parts.forEach((part, index) => {
        const hits = covered.slice(offset, offset + part.length).filter(Boolean).length;
        if (hits > part.length / 2) items.add(index);
        offset += part.length;
    });

    return {items, score: covered.filter(Boolean).length};
}

export function findPassage(pages: string[][], passage: string): PassageMatch | null {
    const needle = normalize(passage);
    const matches = dropRepeatedLines(pages.map(items => items.map(normalize))).map(parts => matchPage(parts, needle));
    const best = Math.max(0, ...matches.map(m => m.score));
    if (best === 0) return null;

    // Pages with only a small overlap share a stray phrase, not the passage.
    return {
        page: matches.findIndex(m => m.score === best) + 1,
        items: new Map(matches.flatMap((m, i) => m.score >= best / 4 ? [[i + 1, m.items] as const] : [])),
    };
}
