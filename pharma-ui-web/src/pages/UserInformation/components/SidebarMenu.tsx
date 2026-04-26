import React from 'react';
import { NavLink } from 'react-router-dom';

interface MenuItemProps {
    icon: React.ReactNode;
    label: string;
    active?: boolean;
}

function MenuItem({ icon, label, active = false }: MenuItemProps) {
    return (
        <div
            className={`w-full flex items-center gap-4 px-6 py-4 text-sm font-semibold transition-all border-l-4 ${
                active
                    ? 'bg-blue-50 text-blue-600 border-blue-600'
                    : 'text-slate-600 border-transparent hover:bg-slate-50 hover:text-slate-900'
            }`}
        >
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

export function SidebarMenu() {
    return (
        <nav className="bg-white rounded-2xl shadow-sm border border-slate-200 overflow-hidden">
            <NavLink to="/profile" end>
                {({ isActive }) => (
                    <MenuItem icon={<ProfileIcon />} label="Personal Information" active={isActive} />
                )}
            </NavLink>
            <NavLink to="/profile/login-history">
                {({ isActive }) => (
                    <MenuItem icon={<HistoryIcon />} label="Login History" active={isActive} />
                )}
            </NavLink>
        </nav>
    );
}
