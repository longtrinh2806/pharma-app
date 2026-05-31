import AppLayout from '@/components/layout/AppLayout';
import { useTranslation } from '@/hooks';

export default function Home() {
    const { t } = useTranslation();
    const tr = t();

    return (
        <AppLayout>
            <div className="p-8">
                <h1 className="text-2xl font-bold text-slate-800">{tr.home.title}</h1>
                <p className="text-slate-500 mt-1">{tr.home.welcome}</p>
            </div>
        </AppLayout>
    );
}
