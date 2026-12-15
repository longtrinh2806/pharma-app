import type {Source} from '@/features/conversation/types';

interface SourceChipsProps {
    sources: Source[];
}

export function SourceChips({sources}: SourceChipsProps) {
    if (sources.length === 0) return null;

    return (
        <div className="not-prose mt-1.5 flex flex-col gap-1.5 max-w-md">
            {sources.map((source, i) => (
                <div
                    key={`${source.drugName}-${source.fileName}-${i}`}
                    title={`Score: ${source.score.toFixed(2)}`}
                    className="rounded-lg border border-bg-400 bg-bg-100 px-3 py-2"
                >
                    <div className="flex items-baseline gap-1.5 text-xs">
                        <span className="font-medium text-text-200">{source.drugName}</span>
                        <span className="text-text-400 truncate">— {source.fileName}</span>
                    </div>
                    {source.chunkText && (
                        <p className="mt-1 text-xs text-text-400 line-clamp-2">{source.chunkText}</p>
                    )}
                </div>
            ))}
        </div>
    );
}
