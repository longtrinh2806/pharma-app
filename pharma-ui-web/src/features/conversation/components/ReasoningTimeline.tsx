import ReactMarkdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import {SourceChips} from '@/features/conversation/components/SourceChips';
import type {ReasoningStep} from '@/features/conversation/types';

function dedent(text: string): string {
    return text.replace(/^[ \t]+/gm, '');
}

const SPINNER_ICON = (
    <svg className="w-3.5 h-3.5 animate-spin" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
        <path strokeLinecap="round"
              d="M12 2v3M12 19v3M4.22 4.22l2.12 2.12M17.66 17.66l2.12 2.12M2 12h3M19 12h3M4.22 19.78l2.12-2.12M17.66 6.34l2.12-2.12"/>
    </svg>
);

const THINKING_ICON = (
    <svg className="w-3.5 h-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
        <circle cx="12" cy="12" r="9"/>
        <path strokeLinecap="round" strokeLinejoin="round" d="M12 7v5l3 3"/>
    </svg>
);

const TOOL_ICON = (
    <svg className="w-3.5 h-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
        <circle cx="11" cy="11" r="7"/>
        <path strokeLinecap="round" d="M21 21l-4.3-4.3"/>
    </svg>
);

const DONE_ICON = (
    <svg className="w-3.5 h-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
        <path strokeLinecap="round" strokeLinejoin="round" d="M5 13l4 4L19 7"/>
    </svg>
);

function stepLabel(step: ReasoningStep): string {
    if (step.kind === 'thinking') return 'Thinking';
    if (step.kind === 'done') return 'Done';
    return step.status === 'running' ? `Searching ${step.toolName}...` : `Searched ${step.toolName}`;
}

function StepIcon({step, showSpinner}: { step: ReasoningStep; showSpinner: boolean }) {
    if (showSpinner) return SPINNER_ICON;
    if (step.kind === 'tool') return TOOL_ICON;
    if (step.kind === 'done') return DONE_ICON;
    return THINKING_ICON;
}

interface ReasoningTimelineProps {
    steps: ReasoningStep[];
    isStreaming: boolean;
}

export function ReasoningTimeline({steps, isStreaming}: ReasoningTimelineProps) {
    if (steps.length === 0) return null;

    return (
        <div className="mb-3 not-prose flex flex-col text-xs text-text-400">
            {steps.map((step, i) => {
                const isLast = i === steps.length - 1;
                const showSpinner = isStreaming && isLast && step.kind !== 'done';

                return (
                    <div key={i} className="flex gap-2.5">
                        <div className="flex flex-col items-center">
                            <span className="shrink-0">
                                <StepIcon step={step} showSpinner={showSpinner}/>
                            </span>
                            {!isLast && <span className="w-px flex-1 bg-bg-400 my-1"/>}
                        </div>
                        <div className="flex-1 min-w-0 pb-3">
                            {step.kind === 'thinking' ? (
                                <details className="group">
                                    <summary
                                        className="cursor-pointer select-none list-none flex items-center gap-1.5 font-medium text-text-400 hover:text-text-200 transition-colors w-fit">
                                        <span>{stepLabel(step)}</span>
                                        <svg className="w-2.5 h-2.5 transition-transform group-open:rotate-90"
                                             viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
                                            <path strokeLinecap="round" strokeLinejoin="round" d="M9 18l6-6-6-6"/>
                                        </svg>
                                    </summary>
                                    <div className="mt-2 text-text-400 prose prose-sm prose-slate max-w-none wrap-anywhere
                                        prose-p:my-1 prose-ul:my-1 prose-li:my-0 prose-strong:text-text-200
                                        prose-pre:whitespace-pre-wrap prose-pre:wrap-break-word">
                                        <ReactMarkdown remarkPlugins={[remarkGfm]}>
                                            {dedent(step.text)}
                                        </ReactMarkdown>
                                    </div>
                                </details>
                            ) : (
                                <>
                                    <span className="font-medium">{stepLabel(step)}</span>
                                    {step.kind === 'tool' && step.sources && step.sources.length > 0 && (
                                        <SourceChips sources={step.sources}/>
                                    )}
                                </>
                            )}
                        </div>
                    </div>
                );
            })}
        </div>
    );
}
