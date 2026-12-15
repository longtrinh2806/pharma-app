import ReactMarkdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import {SourceChips} from '@/features/conversation/components/SourceChips';
import {useTranslation} from '@/shared/hooks';
import type {ReasoningStep} from '@/features/conversation/types';

function dedent(text: string): string {
    return text.replace(/^[ \t]+/gm, '');
}

const MARKDOWN_LIST_RE = /(^|\n)\s*[-*]\s/;

function splitIntoSentences(text: string): string[] {
    return text.split(/(?<=[.!?])\s+/).map(s => s.trim()).filter(Boolean);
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

type ChatTranslations = ReturnType<typeof useTranslation>['t'] extends () => infer T
    ? T extends { chat: infer C } ? C : never
    : never;

function stepLabel(step: ReasoningStep, tr: ChatTranslations): string {
    if (step.kind === 'thinking') return tr.reasoningThinking;
    if (step.kind === 'done') return tr.reasoningDone;

    if (step.query) {
        return step.status === 'running' ? tr.toolRunningQuery(step.query) : tr.toolDoneQuery(step.query);
    }
    const toolLabel = tr.tools[step.toolName] ?? step.toolName;
    return step.status === 'running' ? tr.toolRunning(toolLabel) : tr.toolDone(toolLabel);
}

function StepIcon({kind, showSpinner}: { kind: ReasoningStep['kind']; showSpinner: boolean }) {
    if (showSpinner) return SPINNER_ICON;
    if (kind === 'tool') return TOOL_ICON;
    if (kind === 'done') return DONE_ICON;
    return THINKING_ICON;
}

type ToolStep = Extract<ReasoningStep, { kind: 'tool' }>;

type DisplayItem =
    | { type: 'single'; step: ReasoningStep; containsLast: boolean }
    | { type: 'group'; toolName: string; steps: ToolStep[]; containsLast: boolean };

// Groups consecutive tool steps that share a toolName so parallel calls (e.g. 8x search_drug)
// render as one collapsible block instead of one line each. Groups only form at size >= 2 so a
// lone tool call still renders inline like before.
function groupSteps(steps: ReasoningStep[]): DisplayItem[] {
    const items: DisplayItem[] = [];
    const lastIndex = steps.length - 1;
    let i = 0;

    while (i < steps.length) {
        const step = steps[i];
        if (step.kind === 'tool') {
            let j = i + 1;
            while (j < steps.length && steps[j].kind === 'tool' && (steps[j] as ToolStep).toolName === step.toolName) {
                j++;
            }
            const run = steps.slice(i, j) as ToolStep[];
            const containsLast = lastIndex >= i && lastIndex < j;
            items.push(run.length >= 2
                ? {type: 'group', toolName: step.toolName, steps: run, containsLast}
                : {type: 'single', step, containsLast});
            i = j;
        } else {
            items.push({type: 'single', step, containsLast: i === lastIndex});
            i += 1;
        }
    }

    return items;
}

interface ReasoningTimelineProps {
    steps: ReasoningStep[];
    isStreaming: boolean;
}

export function ReasoningTimeline({steps, isStreaming}: ReasoningTimelineProps) {
    const {t} = useTranslation();
    const tr = t().chat;

    if (steps.length === 0) return null;

    const items = groupSteps(steps);

    return (
        <div className="mb-3 not-prose flex flex-col text-xs text-text-400">
            {items.map((item, i) => {
                const isLast = i === items.length - 1;

                if (item.type === 'group') {
                    const isRunning = item.steps[item.steps.length - 1].status === 'running';
                    const showSpinner = isStreaming && item.containsLast && isRunning;
                    const groupLabel = isRunning ? tr.toolGroupRunning(item.steps.length) : tr.toolGroupDone(item.steps.length);

                    return (
                        <div key={i} className="flex gap-2.5">
                            <div className="flex flex-col items-center">
                                <span className="shrink-0">
                                    <StepIcon kind="tool" showSpinner={showSpinner}/>
                                </span>
                                {!isLast && <span className="w-px flex-1 bg-bg-400 my-1"/>}
                            </div>
                            <div className="flex-1 min-w-0 pb-3">
                                <details className="group">
                                    <summary
                                        className="cursor-pointer select-none list-none flex items-center gap-1.5 font-medium text-text-400 hover:text-text-200 transition-colors w-fit">
                                        <span>{groupLabel}</span>
                                        <svg className="w-2.5 h-2.5 transition-transform group-open:rotate-90"
                                             viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
                                            <path strokeLinecap="round" strokeLinejoin="round" d="M9 18l6-6-6-6"/>
                                        </svg>
                                    </summary>
                                    <div className="mt-2 flex flex-col gap-2">
                                        {item.steps.map((s, si) => (
                                            <div key={si} className="rounded-lg border border-bg-400 bg-bg-100/50 p-2.5">
                                                <span className="font-medium text-text-200">{stepLabel(s, tr)}</span>
                                                {s.sources && s.sources.length > 0 ? (
                                                    <SourceChips sources={s.sources}/>
                                                ) : s.status === 'done' && (
                                                    <p className="mt-1 text-text-400">{tr.toolNoResults}</p>
                                                )}
                                            </div>
                                        ))}
                                    </div>
                                </details>
                            </div>
                        </div>
                    );
                }

                const {step} = item;
                const showSpinner = isStreaming && item.containsLast && step.kind !== 'done';

                return (
                    <div key={i} className="flex gap-2.5">
                        <div className="flex flex-col items-center">
                            <span className="shrink-0">
                                <StepIcon kind={step.kind} showSpinner={showSpinner}/>
                            </span>
                            {!isLast && <span className="w-px flex-1 bg-bg-400 my-1"/>}
                        </div>
                        <div className="flex-1 min-w-0 pb-3">
                            {step.kind === 'thinking' ? (
                                <details className="group">
                                    <summary
                                        className="cursor-pointer select-none list-none flex items-center gap-1.5 font-medium text-text-400 hover:text-text-200 transition-colors w-fit">
                                        <span>{stepLabel(step, tr)}</span>
                                        <svg className="w-2.5 h-2.5 transition-transform group-open:rotate-90"
                                             viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
                                            <path strokeLinecap="round" strokeLinejoin="round" d="M9 18l6-6-6-6"/>
                                        </svg>
                                    </summary>
                                    <div className="mt-2 text-text-400 prose prose-sm prose-slate max-w-none wrap-anywhere
                                        prose-p:my-1 prose-ul:my-1 prose-li:my-0 prose-strong:text-text-200
                                        prose-pre:whitespace-pre-wrap prose-pre:wrap-break-word">
                                        {MARKDOWN_LIST_RE.test(step.text) ? (
                                            <ReactMarkdown remarkPlugins={[remarkGfm]}>
                                                {dedent(step.text)}
                                            </ReactMarkdown>
                                        ) : (
                                            <ul className="list-disc pl-4 space-y-1">
                                                {splitIntoSentences(step.text).map((sentence, si) => (
                                                    <li key={si}>{sentence}</li>
                                                ))}
                                            </ul>
                                        )}
                                    </div>
                                </details>
                            ) : (
                                <>
                                    <span className="font-medium">{stepLabel(step, tr)}</span>
                                    {step.kind === 'tool' && (
                                        step.sources && step.sources.length > 0 ? (
                                            <SourceChips sources={step.sources}/>
                                        ) : step.status === 'done' && (
                                            <p className="mt-1 text-text-400">{tr.toolNoResults}</p>
                                        )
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
