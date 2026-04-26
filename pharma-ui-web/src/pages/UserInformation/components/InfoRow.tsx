interface InfoRowProps {
    label: string;
    value: string;
    isStatus?: boolean;
    statusActive?: boolean;
}

export function InfoRow({ label, value, isStatus = false, statusActive = false }: InfoRowProps) {
    return (
        <div className="flex flex-col sm:flex-row sm:items-center justify-between py-6 border-b border-slate-50 last:border-0 group hover:bg-slate-50/50 px-4 -mx-4 rounded-lg transition-colors">
            <span className="text-slate-500 font-medium text-sm mb-1 sm:mb-0 shrink-0 w-44">{label}</span>
            <span className={`font-semibold text-right ${isStatus ? (statusActive ? 'text-green-600' : 'text-slate-400') : 'text-slate-800'}`}>
                {value}
            </span>
        </div>
    );
}
