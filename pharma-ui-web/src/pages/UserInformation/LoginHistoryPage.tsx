import { Card } from '@/components/ui';
import { LoginHistoryView } from './components/LoginHistoryView';

export default function LoginHistoryPage() {
    return (
        <Card className="p-0 border-slate-200 shadow-sm overflow-hidden bg-white rounded-2xl max-w-none">
            <div className="px-8 py-5 border-b border-slate-100 bg-white">
                <h2 className="text-xl font-bold text-slate-800 text-center">Login History</h2>
            </div>
            <div className="p-8 lg:p-12">
                <LoginHistoryView />
            </div>
        </Card>
    );
}
