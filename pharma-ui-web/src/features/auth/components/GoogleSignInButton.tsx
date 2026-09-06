import { useEffect, useRef, useState } from 'react';
import { GoogleLogin } from '@react-oauth/google';

// GSI renders a fixed-pixel button; it won't shrink below ~200px or grow past 400px.
const MIN_WIDTH = 200;
const MAX_WIDTH = 400;

interface GoogleSignInButtonProps {
    onSuccess: (credential?: string) => void;
    onError: () => void;
}

/**
 * Wraps GSI's fixed-width button and re-renders it at the container's current
 * width (clamped to GSI's allowed range) so it stays aligned on mobile and tablet.
 */
export function GoogleSignInButton({ onSuccess, onError }: GoogleSignInButtonProps) {
    const containerRef = useRef<HTMLDivElement>(null);
    const [width, setWidth] = useState<number>();

    useEffect(() => {
        const el = containerRef.current;
        if (!el) return;

        const update = () => {
            const available = Math.round(el.getBoundingClientRect().width);
            setWidth(Math.max(MIN_WIDTH, Math.min(MAX_WIDTH, available)));
        };

        update();
        const observer = new ResizeObserver(update);
        observer.observe(el);
        return () => observer.disconnect();
    }, []);

    return (
        <div ref={containerRef} className="flex w-full justify-center overflow-hidden">
            {width !== undefined && (
                <GoogleLogin
                    text="continue_with"
                    shape="rectangular"
                    size="large"
                    logo_alignment="center"
                    width={String(width)}
                    onSuccess={cred => onSuccess(cred.credential)}
                    onError={onError}
                />
            )}
        </div>
    );
}
