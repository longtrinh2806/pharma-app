/**
 * A thin wrapper around localStorage with consistent prefixing and JSON support.
 */

const PREFIX = 'pharma_';

export const storage = {
    get: <T>(key: string): T | null => {
        try {
            const value = localStorage.getItem(`${PREFIX}${key}`);
            return value ? (JSON.parse(value) as T) : null;
        } catch (error) {
            console.error(`Error reading from localStorage: ${key}`, error);
            return null;
        }
    },

    set: <T>(key: string, value: T): void => {
        try {
            localStorage.setItem(`${PREFIX}${key}`, JSON.stringify(value));
        } catch (error) {
            console.error(`Error writing to localStorage: ${key}`, error);
        }
    },

    remove: (key: string): void => {
        localStorage.removeItem(`${PREFIX}${key}`);
    },

    clear: (): void => {
        // Only clear keys with our prefix to be safe
        Object.keys(localStorage)
            .filter(key => key.startsWith(PREFIX))
            .forEach(key => localStorage.removeItem(key));
    },
};
