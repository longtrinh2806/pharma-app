import { useState, useRef, useEffect } from 'react';
import { useTranslation, useAuth } from '@/hooks';

const SUGGESTIONS = [
    { key: 'drugInteraction', icon: '💊', en: 'Drug interactions', vi: 'Tương tác thuốc' },
    { key: 'sideEffects', icon: '⚕️', en: 'Side effects lookup', vi: 'Tra cứu tác dụng phụ' },
    { key: 'dosage', icon: '📋', en: 'Dosage guidelines', vi: 'Hướng dẫn liều dùng' },
    { key: 'mechanism', icon: '🔬', en: 'Mechanism of action', vi: 'Cơ chế tác dụng' },
];

function getGreeting(tr: { goodMorning: string; goodAfternoon: string; goodEvening: string }) {
    const hour = new Date().getHours();
    if (hour < 12) return tr.goodMorning;
    if (hour < 18) return tr.goodAfternoon;
    return tr.goodEvening;
}

export default function Home() {
    const { t, locale } = useTranslation();
    const { userProfile, user } = useAuth();
    const tr = t();

    const [message, setMessage] = useState('');
    const [chatStarted, setChatStarted] = useState(false);
    const textareaRef = useRef<HTMLTextAreaElement>(null);

    const firstName = userProfile?.firstName || user?.email?.split('@')[0] || '';

    useEffect(() => {
        if (textareaRef.current) {
            textareaRef.current.style.height = 'auto';
            textareaRef.current.style.height = `${Math.min(textareaRef.current.scrollHeight, 200)}px`;
        }
    }, [message]);

    const handleSend = () => {
        if (!message.trim()) return;
        setChatStarted(true);
        // TODO: createConversation() + sendMessage() when backend ready
    };

    const inputBox = (
        <div className="flex items-end gap-3 bg-white border border-slate-200 rounded-2xl px-4 py-3 shadow-sm focus-within:border-slate-400 transition-colors">
            <textarea
                ref={textareaRef}
                rows={1}
                value={message}
                onChange={e => setMessage(e.target.value)}
                onKeyDown={e => {
                    if (e.key === 'Enter' && !e.shiftKey) {
                        e.preventDefault();
                        handleSend();
                    }
                }}
                placeholder={tr.chat.messagePlaceholder}
                className="flex-1 resize-none bg-transparent text-sm text-slate-800 placeholder-slate-400 outline-none leading-relaxed text-center"
                style={{ minHeight: '24px', maxHeight: '200px' }}
            />
            <button
                disabled={!message.trim()}
                onClick={handleSend}
                className="shrink-0 w-8 h-8 rounded-full bg-slate-800 text-white flex items-center justify-center disabled:opacity-30 disabled:cursor-not-allowed hover:bg-slate-700 transition-colors"
                title={tr.chat.send}
            >
                <svg className="w-4 h-4" viewBox="0 0 20 20" fill="currentColor">
                    <path fillRule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm3.707-8.707l-3-3a1 1 0 00-1.414 1.414L10.586 9H7a1 1 0 100 2h3.586l-1.293 1.293a1 1 0 101.414 1.414l3-3a1 1 0 000-1.414z" clipRule="evenodd" />
                </svg>
            </button>
        </div>
    );

    /* ── Welcome state: everything centered ── */
    if (!chatStarted) {
        return (
            <div className="flex-1 bg-white flex flex-col items-center justify-center px-6 py-8 overflow-auto">
                <h1 className="text-3xl font-semibold text-slate-800 mb-8 text-center">
                    {getGreeting(tr.chat)}{firstName ? `, ${firstName}` : ''}
                </h1>

                <div className="w-full max-w-2xl">{inputBox}</div>

                <div className="flex flex-wrap gap-2 justify-center max-w-xl mt-4">
                    {SUGGESTIONS.map(s => (
                        <button
                            key={s.key}
                            onClick={() => setMessage(locale === 'vi' ? s.vi : s.en)}
                            className="flex items-center gap-1.5 px-3.5 py-2 rounded-full border border-slate-200 text-sm text-slate-600 hover:bg-slate-50 hover:border-slate-300 transition-colors"
                        >
                            <span>{s.icon}</span>
                            <span>{locale === 'vi' ? s.vi : s.en}</span>
                        </button>
                    ))}
                </div>
            </div>
        );
    }

    /* ── Chat state: messages fill top, input pinned to bottom ── */
    return (
        <div className="flex-1 min-h-0 bg-white flex flex-col">
            {/* Messages area — placeholder until SendMessage is implemented */}
            <div className="flex-1 overflow-y-auto px-4 py-6">
                <div className="max-w-2xl mx-auto space-y-4">
                    {/* TODO: render actual messages here */}
                </div>
            </div>

            {/* Input pinned to bottom */}
            <div className="px-4 pb-4 pt-2 max-w-2xl w-full mx-auto">
                {inputBox}
            </div>
        </div>
    );
}
