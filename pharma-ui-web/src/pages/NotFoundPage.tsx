import { useNavigate } from 'react-router-dom';
import { useAuth, useTranslation } from '@/shared/hooks';

export default function NotFoundPage() {
    const navigate = useNavigate();
    const { isAuthenticated } = useAuth();
    const { t } = useTranslation();
    const tr = t().notFound;

    return (
        <div className="min-h-screen bg-slate-50 flex flex-col items-center justify-center p-4">
            <div className="text-center max-w-md">
                <p className="text-8xl font-extrabold text-blue-500 mb-2">404</p>
                <h1 className="text-2xl font-bold text-slate-800 mb-2">{tr.title}</h1>
                <p className="text-slate-500 mb-8">{tr.subtitle}</p>
                <button
                    onClick={() => navigate(isAuthenticated ? '/home' : '/login')}
                    className="inline-flex items-center gap-2 rounded-xl bg-blue-500 px-6 py-3 text-sm font-semibold text-white hover:bg-blue-600 transition-colors"
                >
                    <span aria-hidden="true">&larr;</span>
                    {tr.backButton}
                </button>
            </div>
        </div>
    );
}
