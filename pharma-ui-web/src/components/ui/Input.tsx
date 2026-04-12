import {forwardRef} from 'react';
import type {InputHTMLAttributes} from 'react';

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
    label?: string;
    error?: string;
}

const Input = forwardRef<HTMLInputElement, InputProps>(
    ({label, error, className = '', ...props}, ref) => {
        return (
            <div className="mb-4">
                {label && (
                    <label className="block text-sm font-medium text-gray-700 mb-1.5">
                        {label}
                    </label>
                )}
                <input
                    ref={ref}
                    className={`
            w-full px-4 py-3 border rounded-lg text-base
            bg-white text-gray-900 placeholder-gray-400
            transition-all duration-200
            focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-transparent
            ${error ? 'border-red-500' : 'border-gray-200'}
            ${props.disabled ? 'bg-gray-50 cursor-not-allowed opacity-60' : ''}
            ${className}
          `}
                    {...props}
                />
                {error && (
                    <p className="text-red-500 text-sm mt-1.5">{error}</p>
                )}
            </div>
        );
    }
);

Input.displayName = 'Input';

export default Input;
