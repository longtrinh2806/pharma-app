import React from 'react';

type BadgeVariant = 'success' | 'warning' | 'error' | 'info' | 'secondary' | 'purple' | 'blue';

interface BadgeProps {
    children: React.ReactNode;
    variant?: BadgeVariant;
    className?: string;
}

const variantStyles: Record<BadgeVariant, string> = {
    success: 'bg-green-100 text-green-700',
    warning: 'bg-yellow-100 text-yellow-700',
    error: 'bg-red-100 text-red-700',
    info: 'bg-blue-100 text-blue-700',
    secondary: 'bg-gray-100 text-gray-700',
    purple: 'bg-purple-100 text-purple-700',
    blue: 'bg-blue-100 text-blue-700',
};

export default function Badge({children, variant = 'secondary', className = ''}: BadgeProps) {
    return (
        <span
            className={`px-4 py-2 rounded-full text-sm font-medium ${variantStyles[variant]} ${className}`}
        >
      {children}
    </span>
    );
}
