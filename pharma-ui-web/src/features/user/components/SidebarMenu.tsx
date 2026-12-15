import React from 'react';
import { NavLink } from 'react-router-dom';
import { useTranslation } from '@/shared/hooks';

interface MenuItemProps {
    icon: React.ReactNode;
    label: string;
    active?: boolean;
}

function SidebarItem({ icon, label, active = false }: MenuItemProps) {
    return (
        <div className={`w-full flex items-center gap-4 px-6 py-4 text-sm font-semibold transition-all border-l-4 ${active ? 'bg-blue-50 text-blue-600 border-blue-600' : 'text-slate-600 border-transparent hover:bg-slate-50 hover:text-slate-900'}`}>
            <span className={active ? 'text-blue-600' : 'text-slate-400'}>{icon}</span>
            {label}
        </div>
    );
}

function TabItem({ icon, label, active = false }: MenuItemProps) {
    return (
        <div className={`flex items-center gap-2 px-4 py-3 text-sm font-semibold whitespace-nowrap border-b-2 transition-all ${active ? 'text-blue-600 border-blue-600' : 'text-slate-500 border-transparent hover:text-slate-800'}`}>
            <span className={active ? 'text-blue-600' : 'text-slate-400'}>{icon}</span>
            {label}
        </div>
    );
}

const ProfileIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
    </svg>
);

const HistoryIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
    </svg>
);

const ShieldIcon = () => (
    <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
    </svg>
);

export function SidebarMenu() {
    const { t } = useTranslation();
    const tr = t().sidebar;

    const NAV_ITEMS = [
        { to: '/profile', end: true, icon: <ProfileIcon />, label: tr.personalInfo },
        { to: '/profile/login-history', end: false, icon: <HistoryIcon />, label: tr.loginHistory },
        { to: '/profile/two-factor-setup', end: false, icon: <ShieldIcon />, label: tr.twoFactorAuth },
    ];

    return (
        <>
            {/* Mobile: horizontal tab strip */}
            <div className="lg:hidden bg-white rounded-2xl shadow-sm border border-slate-200 overflow-x-auto">
                <div className="flex">
                    {NAV_ITEMS.map(item => (
                        <NavLink key={item.to} to={item.to} end={item.end}>
                            {({ isActive }) => (
                                <TabItem icon={item.icon} label={item.label} active={isActive} />
                            )}
                        </NavLink>
                    ))}
                </div>
            </div>

            {/* Desktop: vertical sidebar */}
            <nav className="hidden lg:block bg-white rounded-2xl shadow-sm border border-slate-200 overflow-hidden">
                {NAV_ITEMS.map(item => (
                    <NavLink key={item.to} to={item.to} end={item.end}>
                        {({ isActive }) => (
                            <SidebarItem icon={item.icon} label={item.label} active={isActive} />
                        )}
                    </NavLink>
                ))}
            </nav>
        </>
    );
}
