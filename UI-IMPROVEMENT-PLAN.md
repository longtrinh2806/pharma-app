# Plan: Improve Chat Sources/Reasoning UI (pharma-ui-web)

Context: chat screen shows the AI assistant's reasoning timeline (thinking, tool
calls, sources) while it searches the drug knowledge base. Issues observed from
a real conversation screenshot are listed below, ordered by priority.

Relevant files:
- `pharma-ui-web/src/features/conversation/components/ReasoningTimeline.tsx`
- `pharma-ui-web/src/features/conversation/components/SourceChips.tsx`
- `pharma-ui-web/src/features/conversation/types.ts`

## 1. Source chips are not clickable
Chips render as static `<div>` ([SourceChips.tsx:13](pharma-ui-web/src/features/conversation/components/SourceChips.tsx#L13)) with no way to open the
source PDF. Users can't verify a citation against the original document.

- Step: check whether the backend exposes a file URL/route for `fileName`
  (or needs one added in `pharma-document-service`).
- Step: turn each chip into a link/button that opens the source file
  (new tab or viewer modal).
- Verify: clicking a chip opens the correct PDF for that `fileName`.

## 2. Duplicate chips for the same file
Multiple chunks from one file (e.g. `guideline-safe-paracetamol-use.pdf`) each
render as a separate full chip, repeating the file name 5x.

- Step: group `sources` by `fileName` in `SourceChips.tsx`, one card per file
  with chunks listed/collapsed underneath.
- Verify: a search returning 5 chunks from 1 file renders 1 file card, not 5.

## 3. Misleading group label ("Searched N drugs")
`tr.toolGroupDone` / `tr.toolGroupRunning` in [ReasoningTimeline.tsx:123](pharma-ui-web/src/features/conversation/components/ReasoningTimeline.tsx#L123) label
grouped tool calls as "drugs", but the grouped items are search *queries*, not
drug names — e.g. "Searched 6 drugs" when it ran 6 different text queries.

- Step: rename label/copy to reflect queries (e.g. "Searched N queries") or
  compute the count from unique `drugName` values if "drugs" is the intended meaning.
- Verify: label matches what's actually enumerated in the expanded list.

## 4. Empty-result searches clutter the timeline
Each failed/empty query renders its own full-width "No new results for this
search" row, pushing the actual answer down.

- Step: collapse consecutive empty-result steps into a single summary line
  (e.g. "3 more searches found nothing") in `groupSteps`/`ReasoningTimeline.tsx`.
- Verify: a run with several empty queries shows one condensed line instead of
  one block per query.

## 5. Raw chunk text has extraction artifacts
`chunkText` in some chips repeats phrases from PDF extraction (e.g. "Guideline
for Safe Paracetamol Use - January 2023 Guideline for Safe Paracetamol Use
January 2023..."), looking broken/unpolished in `SourceChips.tsx:23`.

- Step: normalize whitespace and strip immediately-repeated substrings before
  display (UI-side cleanup only — chunking quality itself is a backend/RAG
  concern, out of scope here).
- Verify: chips with known-duplicated source text render cleaned, non-repeating text.

---
Not yet prioritized/scheduled — pick items to implement individually.
