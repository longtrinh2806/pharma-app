import {useState, useEffect, useRef} from 'react';
import {useNavigate, useLocation} from 'react-router-dom';
import {LanguageSwitcher} from '@/shared/components/ui';
import {useAuth, useTranslation} from '@/shared/hooks';
import {useProfileQuery} from '@/features/user/hooks/useProfileQuery';
import {useConversationsInfiniteQuery} from '@/features/conversation/hooks/useConversationsInfiniteQuery';
import type {ConversationSummary} from '@/features/conversation/types';

const PANEL_ICON = (
    <svg className="w-[18px] h-[18px]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
        <rect x="3" y="3" width="18" height="18" rx="2"/>
        <path strokeLinecap="round" d="M9 3v18"/>
    </svg>
);

function groupConversations(conversations: ConversationSummary[], labels: {
    today: string;
    yesterday: string;
    lastWeek: string;
    older: string
}) {
    const now = new Date();
    const startOfToday = new Date(now.getFullYear(), now.getMonth(), now.getDate());
    const startOfYesterday = new Date(startOfToday);
    startOfYesterday.setDate(startOfYesterday.getDate() - 1);
    const startOfWeek = new Date(startOfToday);
    startOfWeek.setDate(startOfWeek.getDate() - 7);

    const groups: { label: string; items: ConversationSummary[] }[] = [
        {label: labels.today, items: []},
        {label: labels.yesterday, items: []},
        {label: labels.lastWeek, items: []},
        {label: labels.older, items: []},
    ];

    for (const conv of conversations) {
        const date = new Date(conv.updatedAt);
        if (date >= startOfToday) groups[0].items.push(conv);
        else if (date >= startOfYesterday) groups[1].items.push(conv);
        else if (date >= startOfWeek) groups[2].items.push(conv);
        else groups[3].items.push(conv);
    }

    return groups.filter(g => g.items.length > 0);
}

export default function AppLayout({children}: { children: React.ReactNode }) {
    return <AppLayoutInner>{children}</AppLayoutInner>;
}

function AppLayoutInner({children}: { children: React.ReactNode }) {
    const navigate = useNavigate();
    const location = useLocation();
    const {user, logout} = useAuth();
    const {data: userProfile} = useProfileQuery();
    const activeConversationId = location.pathname.startsWith('/chat/')
        ? location.pathname.split('/chat/')[1]
        : null;
    const {t} = useTranslation();
    const {
        data: conversationPages,
        isPending: isLoadingConversations,
        isFetchingNextPage,
        hasNextPage,
        fetchNextPage,
    } = useConversationsInfiniteQuery();
    const conversations = conversationPages?.pages.flatMap(page => page.items) ?? [];
    const loading = isLoadingConversations || isFetchingNextPage;

    const [showProfileDropdown, setShowProfileDropdown] = useState(false);
    const [sidebarOpen, setSidebarOpen] = useState(false);
    const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
    const dropdownRef = useRef<HTMLDivElement>(null);
    const sentinelRef = useRef<HTMLDivElement>(null);
    const listRef = useRef<HTMLDivElement>(null);

    const tr = t();

    useEffect(() => {
        const handleClickOutside = (e: MouseEvent) => {
            if (dropdownRef.current && !dropdownRef.current.contains(e.target as Node)) {
                setShowProfileDropdown(false);
            }
        };
        if (showProfileDropdown) document.addEventListener('mousedown', handleClickOutside);
        return () => document.removeEventListener('mousedown', handleClickOutside);
    }, [showProfileDropdown]);

    useEffect(() => {
        const el = sentinelRef.current;
        if (!el || !hasNextPage) return;
        const observer = new IntersectionObserver(
            entries => {
                if (entries[0].isIntersecting) fetchNextPage();
            },
            {root: listRef.current, threshold: 0.1}
        );
        observer.observe(el);
        return () => observer.disconnect();
    }, [hasNextPage, fetchNextPage]);

    const getInitial = () => {
        if (userProfile?.firstName) return userProfile.firstName[0].toUpperCase();
        if (userProfile?.email) return userProfile.email[0].toUpperCase();
        if (user?.email) return user.email[0].toUpperCase();
        return '?';
    };

    const displayName = userProfile?.firstName
        ? `${userProfile.firstName} ${userProfile.lastName || ''}`.trim()
        : userProfile?.email || user?.email || 'User';

    const DROPDOWN_ITEMS = [
        {
            label: tr.sidebar.settings,
            path: '/profile',
            icon: <path fillRule="evenodd"
                        d="M11.49 3.17c-.38-1.56-2.6-1.56-2.98 0a1.532 1.532 0 01-2.286.948c-1.372-.836-2.942.734-2.106 2.106.54.886.061 2.042-.947 2.287-1.561.379-1.561 2.6 0 2.978a1.532 1.532 0 01.947 2.287c-.836 1.372.734 2.942 2.106 2.106a1.532 1.532 0 012.287.947c.379 1.561 2.6 1.561 2.978 0a1.533 1.533 0 012.287-.947c1.372.836 2.942-.734 2.106-2.106a1.533 1.533 0 01.947-2.287c1.561-.379 1.561-2.6 0-2.978a1.532 1.532 0 01-.947-2.287c.836-1.372-.734-2.942-2.106-2.106a1.532 1.532 0 01-2.287-.947zM10 13a3 3 0 100-6 3 3 0 000 6z"
                        clipRule="evenodd"/>,
        },
        {
            label: tr.sidebar.documentUpload,
            path: '/documents',
            icon: <path fillRule="evenodd"
                        d="M3 17a1 1 0 011-1h12a1 1 0 110 2H4a1 1 0 01-1-1zM6.293 6.707a1 1 0 010-1.414l3-3a1 1 0 011.414 0l3 3a1 1 0 01-1.414 1.414L11 5.414V13a1 1 0 11-2 0V5.414L7.707 6.707a1 1 0 01-1.414 0z"
                        clipRule="evenodd"/>,
        },
    ];

    const groups = groupConversations(conversations, {
        today: tr.chat.today,
        yesterday: tr.chat.yesterday,
        lastWeek: tr.chat.lastWeek,
        older: tr.chat.older,
    });

    return (
        <div className="h-screen bg-slate-50 flex overflow-hidden">
            {/* Mobile overlay */}
            {sidebarOpen && (
                <div
                    className="fixed inset-0 z-30 bg-black/40 lg:hidden"
                    onClick={() => setSidebarOpen(false)}
                />
            )}

            {/* Sidebar */}
            <aside
                className={`fixed inset-y-0 left-0 z-40 bg-white border-r border-slate-200 flex flex-col shrink-0 overflow-hidden transition-all duration-200 lg:static lg:translate-x-0 ${sidebarOpen ? 'translate-x-0 w-60' : '-translate-x-full w-60'} ${sidebarCollapsed ? 'lg:w-14' : 'lg:w-60'}`}>

                {/* Sidebar header */}
                <div className="h-14 flex items-center border-b border-slate-100 shrink-0 px-3">
                    {/* App name: always on mobile; on desktop only when not collapsed */}
                    <span
                        className={`font-bold text-slate-800 text-base tracking-tight flex-1 pl-1 ${sidebarCollapsed ? 'lg:hidden' : ''}`}>
                        Pharma App
                    </span>

                    {/* Desktop only: collapse button (sidebar expanded) */}
                    {!sidebarCollapsed && (
                        <button
                            onClick={() => setSidebarCollapsed(true)}
                            className="hidden lg:flex p-1.5 text-slate-400 hover:text-slate-700 hover:bg-slate-100 rounded-lg transition-colors"
                        >
                            {PANEL_ICON}
                        </button>
                    )}

                    {/* Desktop only: expand button (sidebar collapsed) */}
                    {sidebarCollapsed && (
                        <button
                            onClick={() => setSidebarCollapsed(false)}
                            className="hidden lg:flex mx-auto p-1.5 text-slate-400 hover:text-slate-700 hover:bg-slate-100 rounded-lg transition-colors"
                        >
                            {PANEL_ICON}
                        </button>
                    )}
                </div>

                {/* Actions section */}
                <div className={`border-b border-slate-100 shrink-0 ${sidebarCollapsed ? 'p-2' : 'p-3'}`}>
                    <button
                        onClick={() => {
                            navigate('/chat');
                            setSidebarOpen(false);
                        }}
                        title={tr.chat.newChat}
                        className={`flex items-center rounded-lg text-sm font-medium text-slate-700 hover:bg-slate-100 transition-colors ${sidebarCollapsed ? 'w-full justify-center p-2' : 'gap-2.5 w-full px-3 py-2'}`}
                    >
                        <svg className="w-4 h-4 text-slate-500 shrink-0" viewBox="0 0 20 20" fill="none"
                             stroke="currentColor" strokeWidth="2">
                            <path strokeLinecap="round" strokeLinejoin="round" d="M10 4v12M4 10h12"/>
                        </svg>
                        {!sidebarCollapsed && <span>{tr.chat.newChat}</span>}
                    </button>
                </div>

                {/* Conversation list — hidden when collapsed */}
                {sidebarCollapsed ? (
                    <div className="flex-1"/>
                ) : (
                    <div ref={listRef} className="flex-1 overflow-y-auto">
                        {conversations.length === 0 && !loading && (
                            <p className="text-xs text-slate-400 text-center px-4 py-8">{tr.chat.noConversations}</p>
                        )}

                        {groups.map(group => (
                            <div key={group.label} className="pt-3">
                                <p className="text-xs font-medium text-slate-400 px-4 pb-1">{group.label}</p>
                                {group.items.map(conv => (
                                    <button
                                        key={conv.conversationId}
                                        onClick={() => {
                                            navigate(`/chat/${conv.conversationId}`);
                                            setSidebarOpen(false);
                                        }}
                                        className={`w-full text-left px-4 py-2 text-sm truncate transition-colors ${conv.conversationId === activeConversationId ? 'bg-slate-100 text-slate-900 font-medium' : 'text-slate-700 hover:bg-slate-50'}`}
                                    >
                                        {conv.title || tr.chat.newConversation}
                                    </button>
                                ))}
                            </div>
                        ))}

                        {loading && (
                            <p className="text-xs text-slate-400 text-center py-4">{tr.chat.loadingConversations}</p>
                        )}

                        <div ref={sentinelRef} className="h-4"/>
                    </div>
                )}

                {/* Bottom: Profile */}
                <div className={`border-t border-slate-100 shrink-0 ${sidebarCollapsed ? 'p-2' : 'p-3'}`}>
                    <div ref={dropdownRef} className="relative">
                        <button
                            onClick={() => setShowProfileDropdown(v => !v)}
                            title={sidebarCollapsed ? displayName : undefined}
                            className={`flex items-center rounded-lg w-full hover:bg-slate-50 transition-colors ${sidebarCollapsed ? 'justify-center p-1' : 'gap-2.5 px-2 py-1.5'}`}
                        >
                            <div
                                className="w-7 h-7 rounded-full bg-slate-900 flex items-center justify-center font-bold text-xs text-white shrink-0">
                                {getInitial()}
                            </div>
                            {!sidebarCollapsed && (
                                <span className="text-sm font-medium text-slate-700 truncate">{displayName}</span>
                            )}
                        </button>

                        {showProfileDropdown && (
                            <div
                                className="absolute bottom-full left-0 mb-1 w-56 bg-white rounded-xl shadow-xl py-1.5 z-50 border border-slate-100">
                                <div className="px-4 py-2.5 border-b border-slate-100 mb-1">
                                    <p className="text-sm font-semibold text-slate-800 truncate">{displayName}</p>
                                    <p className="text-xs text-slate-400 truncate">{userProfile?.email ?? user?.email}</p>
                                </div>

                                {DROPDOWN_ITEMS.map(({label, path, icon}) => (
                                    <button
                                        key={path}
                                        onClick={() => {
                                            setShowProfileDropdown(false);
                                            navigate(path);
                                        }}
                                        className="w-full text-left px-4 py-2.5 text-sm text-slate-700 hover:bg-slate-50 flex items-center gap-3 transition-colors"
                                    >
                                        <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4 text-slate-400"
                                             viewBox="0 0 20 20" fill="currentColor">
                                            {icon}
                                        </svg>
                                        {label}
                                    </button>
                                ))}

                                <div className="border-t border-slate-100 mt-1 pt-1">
                                    <button
                                        onClick={() => {
                                            setShowProfileDropdown(false);
                                            logout();
                                            navigate('/login');
                                        }}
                                        className="w-full text-left px-4 py-2.5 text-sm text-red-500 hover:bg-red-50 flex items-center gap-3 transition-colors"
                                    >
                                        <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4" viewBox="0 0 20 20"
                                             fill="currentColor">
                                            <path fillRule="evenodd"
                                                  d="M3 3a1 1 0 00-1 1v12a1 1 0 102 0V4a1 1 0 00-1-1zm10.293 9.293a1 1 0 001.414 1.414l3-3a1 1 0 000-1.414l-3-3a1 1 0 10-1.414 1.414L14.586 9H7a1 1 0 100 2h7.586l-1.293 1.293z"
                                                  clipRule="evenodd"/>
                                        </svg>
                                        {tr.home.logout}
                                    </button>
                                </div>
                            </div>
                        )}
                    </div>
                </div>
            </aside>

            {/* Main area */}
            <div className="flex-1 flex flex-col min-w-0">
                {/* Header — mobile hamburger + language switcher */}
                <header
                    className="h-14 bg-white border-b border-slate-200 flex items-center px-4 sm:px-6 gap-4 shrink-0 lg:border-b-0">
                    <button
                        className="lg:hidden p-2 -ml-1 text-slate-600 hover:bg-slate-100 rounded-lg transition-colors"
                        onClick={() => setSidebarOpen(v => !v)}
                        aria-label="Open menu"
                    >
                        <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2"
                                  d="M4 6h16M4 12h16M4 18h16"/>
                        </svg>
                    </button>

                    <div className="flex-1"/>

                    <LanguageSwitcher/>
                </header>

                <main className="flex-1 min-h-0 flex flex-col">
                    {children}
                </main>
            </div>
        </div>
    );
}
