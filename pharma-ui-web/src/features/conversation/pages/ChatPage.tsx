import {useState, useReducer, useRef, useEffect, useCallback, lazy, Suspense} from 'react';
import {useParams, useNavigate} from 'react-router-dom';
import ReactMarkdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import {useQueryClient} from '@tanstack/react-query';
import {useTranslation, useAuth} from '@/shared/hooks';
import {useProfileQuery} from '@/features/user/hooks/useProfileQuery';
import {conversationService} from '@/features/conversation/services/conversationService';
import {useConversationDetailQuery} from '@/features/conversation/hooks/useConversationDetailQuery';
import {conversationKeys} from '@/features/conversation/queryKeys';
import {ReasoningTimeline} from '@/features/conversation/components/ReasoningTimeline';
import type {ChatMessage, ReasoningStep, Source, ToolCall} from '@/features/conversation/types';
import {PdfPreviewContext, type PdfPreviewTarget} from '@/features/documents/pdfPreviewContext';

// pdf.js is large, so it is only downloaded when a preview is first opened.
const PdfPreviewPanel = lazy(() => import('@/features/documents/components/PdfPreviewPanel'));

const SUGGESTIONS = [
    {key: 'drugInteraction', icon: '💊', en: 'Drug interactions', vi: 'Tương tác thuốc'},
    {key: 'sideEffects', icon: '⚕️', en: 'Side effects lookup', vi: 'Tra cứu tác dụng phụ'},
    {key: 'dosage', icon: '📋', en: 'Dosage guidelines', vi: 'Hướng dẫn liều dùng'},
    {key: 'mechanism', icon: '🔬', en: 'Mechanism of action', vi: 'Cơ chế tác dụng'},
];

function getGreeting(tr: { goodMorning: string; goodAfternoon: string; goodEvening: string }) {
    const hour = new Date().getHours();
    if (hour < 12) return tr.goodMorning;
    if (hour < 18) return tr.goodAfternoon;
    return tr.goodEvening;
}

// Rebuilds the timeline of a stored answer in the shape the live stream produces.
function toSteps(toolCalls: ToolCall[]): ReasoningStep[] {
    return [
        ...toolCalls.map(call => ({
            kind: 'tool' as const,
            toolUseId: call.toolUseId,
            toolName: call.toolName,
            status: 'done' as const,
            query: call.query ?? undefined,
            sources: call.sources.length > 0 ? call.sources : undefined,
        })),
        {kind: 'done'},
    ];
}

// --- Chat state machine ---

type Phase = 'idle' | 'loading' | 'streaming';

interface ChatState {
    phase: Phase;
    messages: ChatMessage[];
    conversationId: string | null;
    chatStarted: boolean;
    needsServerLoad: boolean;
}

type ChatAction =
    | { type: 'RESET' }
    | { type: 'LOAD_START'; conversationId: string }
    | { type: 'LOAD_SUCCESS'; messages: ChatMessage[] }
    | { type: 'LOAD_DONE' }
    | { type: 'SEND'; text: string }
    | { type: 'SET_CONVERSATION_ID'; id: string }
    | { type: 'STREAM_START' }
    | { type: 'APPEND_TEXT'; chunk: string }
    | { type: 'APPEND_THINKING'; chunk: string }
    | { type: 'TOOL_USE'; toolUseId: string; toolName: string; input?: Record<string, unknown> }
    | { type: 'TOOL_DONE' }
    | { type: 'SOURCES'; toolUseId: string; sources: Source[] }
    | { type: 'STREAM_DONE' }
    | { type: 'ERROR' };

const initialState: ChatState = {
    phase: 'idle',
    messages: [],
    conversationId: null,
    chatStarted: false,
    needsServerLoad: false,
};

function chatReducer(state: ChatState, action: ChatAction): ChatState {
    switch (action.type) {
        case 'RESET':
            return initialState;

        case 'LOAD_START':
            return {
                ...state,
                phase: 'loading',
                conversationId: action.conversationId,
                chatStarted: true,
                needsServerLoad: true
            };

        case 'LOAD_SUCCESS':
            return {...state, messages: action.messages, needsServerLoad: false};

        case 'LOAD_DONE':
            return {...state, phase: 'idle'};

        case 'SEND':
            return {
                ...state,
                phase: 'loading',
                chatStarted: true,
                messages: [...state.messages, {role: 'user', content: action.text}],
            };

        case 'SET_CONVERSATION_ID':
            return {...state, conversationId: action.id};

        case 'STREAM_START':
            return {
                ...state,
                phase: 'streaming',
                messages: [...state.messages, {role: 'assistant', content: '', steps: []}],
            };

        case 'APPEND_TEXT': {
            const msgs = [...state.messages];
            const last = msgs[msgs.length - 1];
            msgs[msgs.length - 1] = {...last, content: last.content + action.chunk};
            return {...state, messages: msgs};
        }

        case 'APPEND_THINKING': {
            const msgs = [...state.messages];
            const last = msgs[msgs.length - 1];
            const steps = last.steps ?? [];
            const lastStep = steps[steps.length - 1];
            const newSteps = lastStep?.kind === 'thinking'
                ? [...steps.slice(0, -1), {...lastStep, text: lastStep.text + action.chunk}]
                : [...steps, {kind: 'thinking' as const, text: action.chunk}];
            msgs[msgs.length - 1] = {...last, steps: newSteps};
            return {...state, messages: msgs};
        }

        case 'TOOL_USE': {
            const msgs = [...state.messages];
            const last = msgs[msgs.length - 1];
            const query = typeof action.input?.query === 'string' ? action.input.query : undefined;
            const steps = [...(last.steps ?? []), {
                kind: 'tool' as const,
                toolUseId: action.toolUseId,
                toolName: action.toolName,
                status: 'running' as const,
                query,
            }];
            msgs[msgs.length - 1] = {...last, steps};
            return {...state, messages: msgs};
        }

        case 'TOOL_DONE': {
            const msgs = [...state.messages];
            const last = msgs[msgs.length - 1];
            const steps = (last.steps ?? []).map(s =>
                s.kind === 'tool' && s.status === 'running' ? {...s, status: 'done' as const} : s
            );
            msgs[msgs.length - 1] = {...last, steps: [...steps, {kind: 'done' as const}]};
            return {...state, messages: msgs};
        }

        case 'SOURCES': {
            const msgs = [...state.messages];
            const last = msgs[msgs.length - 1];
            const steps = [...(last.steps ?? [])];
            const i = steps.findIndex(s => s.kind === 'tool' && s.toolUseId === action.toolUseId);
            const step = steps[i];
            if (step?.kind === 'tool') steps[i] = {...step, sources: action.sources};
            msgs[msgs.length - 1] = {...last, steps};
            return {...state, messages: msgs};
        }

        case 'STREAM_DONE':
            return {...state, phase: 'idle'};

        case 'ERROR': {
            const msgs = [...state.messages];
            const last = msgs[msgs.length - 1];
            const errorMsg = 'Something went wrong. Please try again.';
            if (last?.role === 'assistant' && !last.content) {
                msgs[msgs.length - 1] = {role: 'assistant', content: errorMsg};
            } else {
                msgs.push({role: 'assistant', content: errorMsg});
            }
            return {...state, phase: 'idle', messages: msgs};
        }

        default:
            return state;
    }
}

export default function ChatPage() {
    const {t, locale} = useTranslation();
    const {user} = useAuth();
    const {data: userProfile} = useProfileQuery();
    const {conversationId: urlConversationId} = useParams<{ conversationId?: string }>();
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const tr = t();

    const [state, dispatch] = useReducer(chatReducer, initialState);
    const [hasContent, setHasContent] = useState(false);
    const [preview, setPreview] = useState<PdfPreviewTarget & { conversationId: string | null } | null>(null);

    const textareaRef = useRef<HTMLTextAreaElement>(null);
    const messagesEndRef = useRef<HTMLDivElement>(null);
    const scrollContainerRef = useRef<HTMLDivElement>(null);
    const userScrolledUp = useRef(false);
    const justCreatedConversationIdRef = useRef<string | null>(null);
    const abortControllerRef = useRef<AbortController | null>(null);

    const {phase, messages, conversationId, chatStarted, needsServerLoad} = state;
    // Close the preview when the user moves to another conversation.
    if (preview && preview.conversationId !== conversationId) setPreview(null);

    const openPreview = useCallback(
        (target: PdfPreviewTarget) => setPreview({...target, conversationId}),
        [conversationId],
    );

    const isLoading = phase === 'loading';
    const isStreaming = phase === 'streaming';
    const firstName = userProfile?.firstName || user?.email?.split('@')[0] || '';

    const {data: conversationDetail, isError: isDetailError} = useConversationDetailQuery(
        needsServerLoad ? urlConversationId : undefined
    );

    useEffect(() => {
        if (!urlConversationId) {
            dispatch({type: 'RESET'});
            return;
        }

        if (justCreatedConversationIdRef.current === urlConversationId) {
            justCreatedConversationIdRef.current = null;
            return;
        }

        dispatch({type: 'LOAD_START', conversationId: urlConversationId});
    }, [urlConversationId]);

    useEffect(() => {
        if (!needsServerLoad) return;

        if (conversationDetail) {
            dispatch({
                type: 'LOAD_SUCCESS',
                messages: conversationDetail.messages.map(m => ({
                    role: m.role,
                    content: m.content,
                    steps: m.toolCalls ? toSteps(m.toolCalls) : undefined,
                })),
            });
            dispatch({type: 'LOAD_DONE'});
        } else if (isDetailError) {
            dispatch({type: 'LOAD_DONE'});
        }
    }, [conversationDetail, isDetailError, needsServerLoad]);

    const isAutoScrollingRef = useRef(false);

    const handleScrollContainer = useCallback(() => {
        if (isAutoScrollingRef.current) return;
        const el = scrollContainerRef.current;
        if (!el) return;
        userScrolledUp.current = el.scrollHeight - el.scrollTop - el.clientHeight > 100;
    }, []);

    useEffect(() => {
        const el = scrollContainerRef.current;
        if (!el || userScrolledUp.current) return;

        isAutoScrollingRef.current = true;
        if (phase === 'streaming') {
            el.scrollTop = el.scrollHeight;
        } else {
            messagesEndRef.current?.scrollIntoView({behavior: 'smooth'});
        }
        requestAnimationFrame(() => {
            isAutoScrollingRef.current = false;
        });
    }, [messages, phase]);

    const handleSend = useCallback(async () => {
        const text = textareaRef.current?.value.trim() ?? '';
        if (!text || phase !== 'idle') return;

        userScrolledUp.current = false;
        textareaRef.current!.value = '';
        textareaRef.current!.style.height = 'auto';
        setHasContent(false);

        dispatch({type: 'SEND', text});

        const controller = new AbortController();
        abortControllerRef.current = controller;

        try {
            let convId = conversationId;
            const isNewConversation = !convId;
            if (!convId) {
                convId = await conversationService.createConversation();
                dispatch({type: 'SET_CONVERSATION_ID', id: convId});
                justCreatedConversationIdRef.current = convId;
                navigate(`/chat/${convId}`, {replace: true});
            }

            dispatch({type: 'STREAM_START'});

            await conversationService.streamMessage(convId, text, {
                onText: chunk => dispatch({type: 'APPEND_TEXT', chunk}),
                onThinking: chunk => dispatch({type: 'APPEND_THINKING', chunk}),
                onToolUse: (toolUseId, toolName, input) => dispatch({type: 'TOOL_USE', toolUseId, toolName, input}),
                onSources: (toolUseId, sources) => dispatch({type: 'SOURCES', toolUseId, sources}),
                onDone: () => dispatch({type: 'TOOL_DONE'}),
            }, controller.signal);

            dispatch({type: 'STREAM_DONE'});
            queryClient.invalidateQueries({queryKey: conversationKeys.detail(convId)});
            if (isNewConversation) queryClient.invalidateQueries({queryKey: conversationKeys.list});
        } catch (err) {
            if (err instanceof DOMException && err.name === 'AbortError') {
                dispatch({type: 'STREAM_DONE'});
            } else {
                dispatch({type: 'ERROR'});
            }
        } finally {
            abortControllerRef.current = null;
        }
    }, [phase, conversationId, navigate, queryClient]);

    const handleStop = useCallback(() => {
        abortControllerRef.current?.abort();
    }, []);

    const inputBox = (
        <div
            className="bg-bg-000 border border-bg-400 rounded-3xl shadow-sm focus-within:border-text-400 focus-within:shadow-md transition-all">
            <textarea
                ref={textareaRef}
                rows={1}
                onInput={e => {
                    const el = e.currentTarget;
                    setHasContent(el.value.trim().length > 0);
                    el.style.height = 'auto';
                    el.style.height = `${Math.min(el.scrollHeight, 200)}px`;
                }}
                onKeyDown={e => {
                    if (e.key === 'Enter' && !e.shiftKey) {
                        e.preventDefault();
                        handleSend();
                    }
                }}
                placeholder={tr.chat.messagePlaceholder}
                className="w-full resize-none bg-transparent text-sm text-text-000 placeholder-text-400 outline-none leading-relaxed px-5 pt-4 pb-2"
                style={{minHeight: '28px', maxHeight: '200px'}}
            />
            <div className="flex items-center justify-end px-3 pb-3">
                <button
                    disabled={phase === 'idle' && !hasContent}
                    onClick={phase === 'idle' ? handleSend : handleStop}
                    className="w-8 h-8 rounded-full bg-slate-800 text-white flex items-center justify-center disabled:opacity-30 disabled:cursor-not-allowed hover:bg-slate-700 transition-colors"
                    title={phase === 'idle' ? tr.chat.send : tr.chat.stop}
                >
                    {phase === 'idle' ? (
                        <svg className="w-4 h-4" viewBox="0 0 24 24" fill="currentColor">
                            <path d="M2.01 21L23 12 2.01 3 2 10l15 2-15 2z"/>
                        </svg>
                    ) : (
                        <svg className="w-3 h-3" viewBox="0 0 24 24" fill="currentColor">
                            <rect x="4" y="4" width="16" height="16" rx="2"/>
                        </svg>
                    )}
                </button>
            </div>
        </div>
    );

    /* ── Welcome state ── */
    if (!chatStarted) {
        return (
            <div className="flex-1 min-h-0 bg-bg-100 flex flex-col overflow-auto">
                <div className="flex-1 flex flex-col items-center justify-center px-4 sm:px-6 py-6 sm:py-8">
                    <h1 className="text-2xl sm:text-3xl font-semibold text-text-000 mb-6 sm:mb-8 text-center">
                        {getGreeting(tr.chat)}{firstName ? `, ${firstName}` : ''}
                    </h1>

                    <div className="w-full max-w-2xl">{inputBox}</div>

                    <div className="flex flex-wrap gap-2 justify-center max-w-xl mt-4">
                        {SUGGESTIONS.map(s => (
                            <button
                                key={s.key}
                                onClick={() => {
                                    if (textareaRef.current) {
                                        textareaRef.current.value = locale === 'vi' ? s.vi : s.en;
                                        setHasContent(true);
                                        textareaRef.current.focus();
                                    }
                                }}
                                className="flex items-center gap-1.5 px-3.5 py-2 rounded-full border border-bg-400 text-sm text-text-200 hover:bg-bg-200 hover:border-text-400 transition-colors"
                            >
                                <span>{s.icon}</span>
                                <span>{locale === 'vi' ? s.vi : s.en}</span>
                            </button>
                        ))}
                    </div>
                </div>
            </div>
        );
    }

    /* ── Chat state ── */
    return (
        <PdfPreviewContext value={openPreview}>
            <div className="flex-1 min-h-0 bg-bg-100 flex">
                <div className="flex-1 min-w-0 flex flex-col">
                    <div ref={scrollContainerRef} onScroll={handleScrollContainer}
                         className="flex-1 overflow-y-auto overflow-x-hidden px-3 sm:px-4 py-4 sm:py-6">
                        <div className="max-w-3xl mx-auto space-y-6">
                            {messages.map((msg, i) => {
                                const isThisMessageStreaming = isStreaming && i === messages.length - 1;
                                return (
                                    <div key={i} className={`flex ${msg.role === 'user' ? 'justify-end' : 'justify-start'}`}>
                                        {msg.role === 'assistant' && (
                                            <div
                                                className="w-7 h-7 rounded-full bg-slate-800 flex items-center justify-center shrink-0 mr-2 mt-0.5">
                                                <span className="text-white text-xs font-bold">AI</span>
                                            </div>
                                        )}
                                        <div className={`text-sm leading-relaxed ${
                                            msg.role === 'user'
                                                ? 'max-w-[85%] sm:max-w-[75%] rounded-2xl rounded-br-sm px-4 py-3 bg-bg-300 text-text-000 whitespace-pre-wrap wrap-break-word'
                                                : 'min-w-0 w-full text-text-000 prose prose-sm prose-slate max-w-none wrap-anywhere'
                                        }`}>
                                            {msg.role === 'user' ? msg.content : (
                                                <>
                                                    {msg.steps && msg.steps.length > 0 && (
                                                        <ReasoningTimeline steps={msg.steps}
                                                                           isStreaming={isThisMessageStreaming}/>
                                                    )}
                                                    <ReactMarkdown remarkPlugins={[remarkGfm]}>
                                                        {msg.content}
                                                    </ReactMarkdown>
                                                </>
                                            )}
                                        </div>
                                    </div>
                                );
                            })}

                            {isLoading && (
                                <div className="flex justify-start">
                                    <div
                                        className="w-7 h-7 rounded-full bg-slate-800 flex items-center justify-center shrink-0 mr-2 mt-0.5">
                                        <span className="text-white text-xs font-bold">AI</span>
                                    </div>
                                    <div
                                        className="px-1 py-3 flex gap-1 items-center">
                                        <span
                                            className="w-1.5 h-1.5 bg-text-400 rounded-full animate-bounce [animation-delay:0ms]"/>
                                        <span
                                            className="w-1.5 h-1.5 bg-text-400 rounded-full animate-bounce [animation-delay:150ms]"/>
                                        <span
                                            className="w-1.5 h-1.5 bg-text-400 rounded-full animate-bounce [animation-delay:300ms]"/>
                                    </div>
                                </div>
                            )}

                            <div ref={messagesEndRef}/>
                        </div>
                    </div>

                    <div className="px-3 sm:px-4 pb-4 pt-2 max-w-2xl w-full mx-auto">
                        {inputBox}
                    </div>
                </div>

                {preview && (
                    <Suspense fallback={null}>
                        <PdfPreviewPanel key={preview.documentId} target={preview} onClose={() => setPreview(null)}/>
                    </Suspense>
                )}
            </div>
        </PdfPreviewContext>
    );
}
