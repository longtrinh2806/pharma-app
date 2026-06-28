import { useOutletContext } from 'react-router-dom';
import { Card, Button } from '@/shared/components/ui';
import { useTranslation } from '@/shared/hooks';
import { useTwoFactorSetup } from '@/features/auth/hooks/useTwoFactorSetup';
import type { ProfileOutletContext } from '@/features/user/types';

export default function TwoFactorSetupPage() {
    const { profile } = useOutletContext<ProfileOutletContext>();
    const { step, setupData, totp, setTotp, isLoading, initialize, verify } = useTwoFactorSetup();
    const { t } = useTranslation();
    const tr = t().twoFactor;

    const alreadyEnabled = profile?.isTwoFactorEnabled && step === 'idle';

    return (
        <Card className="p-0 border-slate-200 shadow-sm overflow-hidden bg-white rounded-2xl max-w-none">
            <div className="px-8 py-5 border-b border-slate-100 bg-white">
                <h2 className="text-xl font-bold text-slate-800 text-center">{tr.title}</h2>
            </div>

            <div className="p-8 lg:p-12">
                {/* Already enabled */}
                {alreadyEnabled && (
                    <div className="flex flex-col items-center gap-6 text-center">
                        <div className="w-20 h-20 rounded-full bg-green-100 flex items-center justify-center">
                            <svg className="w-10 h-10 text-green-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
                            </svg>
                        </div>
                        <div>
                            <p className="text-lg font-bold text-green-700">{tr.alreadyEnabled}</p>
                            <p className="text-slate-500 text-sm mt-1">{tr.alreadyEnabledDesc}</p>
                        </div>
                    </div>
                )}

                {/* Step: idle — not yet enabled */}
                {!alreadyEnabled && step === 'idle' && (
                    <div className="flex flex-col items-center gap-6 text-center max-w-md mx-auto">
                        <div className="w-20 h-20 rounded-full bg-blue-50 flex items-center justify-center">
                            <svg className="w-10 h-10 text-blue-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z" />
                            </svg>
                        </div>
                        <div>
                            <p className="text-lg font-bold text-slate-800">{tr.protectTitle}</p>
                            <p className="text-slate-500 text-sm mt-1">{tr.protectDesc}</p>
                        </div>
                        <Button
                            onClick={initialize}
                            disabled={isLoading}
                            className="px-10 py-3 bg-blue-600 hover:bg-blue-700 text-white font-bold rounded-xl border-none transition-all hover:scale-105 active:scale-95 flex items-center gap-2"
                        >
                            {isLoading ? (
                                <>
                                    <div className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                                    {tr.initializing}
                                </>
                            ) : tr.enableButton}
                        </Button>
                    </div>
                )}

                {/* Step: setup — show QR + backup codes + verify */}
                {step === 'setup' && setupData && (
                    <div className="flex flex-col items-center gap-8 max-w-lg mx-auto">
                        {/* QR Code */}
                        <div className="flex flex-col items-center gap-3">
                            <p className="text-sm font-semibold text-slate-600 text-center">{tr.scanQr}</p>
                            <div className="p-3 bg-white border-2 border-slate-200 rounded-2xl shadow-sm">
                                <img
                                    src={`data:image/png;base64,${setupData.qrCodeImageBase64}`}
                                    alt="2FA QR Code"
                                    className="w-48 h-48"
                                />
                            </div>
                        </div>

                        {/* Backup codes */}
                        <div className="w-full">
                            <p className="text-sm font-semibold text-slate-700 mb-2 text-center">{tr.saveBackupCodes}</p>
                            <p className="text-xs text-slate-400 text-center mb-3">{tr.backupCodesDesc}</p>
                            <div className="grid grid-cols-2 gap-2">
                                {setupData.backupCodes.map((code, i) => (
                                    <div key={i} className="font-mono text-sm text-center py-2 px-3 bg-slate-50 border border-slate-200 rounded-lg text-slate-700 tracking-widest">
                                        {code}
                                    </div>
                                ))}
                            </div>
                        </div>

                        {/* TOTP verify */}
                        <div className="w-full flex flex-col gap-3">
                            <p className="text-sm font-semibold text-slate-700 text-center">{tr.enterCode}</p>
                            <input
                                type="text"
                                inputMode="numeric"
                                maxLength={6}
                                value={totp}
                                onChange={e => setTotp(e.target.value.replace(/\D/g, ''))}
                                placeholder="000000"
                                className="w-full text-center text-2xl font-mono tracking-[0.5em] py-3 px-4 border-2 border-slate-200 rounded-xl focus:outline-none focus:border-blue-500 transition-colors"
                            />
                            <Button
                                onClick={verify}
                                disabled={isLoading || totp.length !== 6}
                                className="w-full py-3 bg-blue-600 hover:bg-blue-700 text-white font-bold rounded-xl border-none transition-all flex items-center justify-center gap-2 disabled:opacity-50 disabled:cursor-not-allowed"
                            >
                                {isLoading ? (
                                    <>
                                        <div className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                                        {tr.verifying}
                                    </>
                                ) : tr.verifyButton}
                            </Button>
                        </div>
                    </div>
                )}

                {/* Step: done */}
                {step === 'done' && (
                    <div className="flex flex-col items-center gap-6 text-center">
                        <div className="w-20 h-20 rounded-full bg-green-100 flex items-center justify-center">
                            <svg className="w-10 h-10 text-green-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
                            </svg>
                        </div>
                        <div>
                            <p className="text-lg font-bold text-green-700">{tr.successTitle}</p>
                            <p className="text-slate-500 text-sm mt-1">{tr.successDesc}</p>
                        </div>
                    </div>
                )}
            </div>
        </Card>
    );
}
