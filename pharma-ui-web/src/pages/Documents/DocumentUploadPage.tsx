import { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button, Input, LanguageSwitcher } from '@/components/ui';
import { documentService, type DrugClass } from '@/services';
import { useTranslation } from '@/hooks';

export default function DocumentUploadPage() {
    const navigate = useNavigate();
    const { t } = useTranslation();

    const [drugName, setDrugName] = useState('');
    const [drugNameError, setDrugNameError] = useState('');

    const [drugClasses, setDrugClasses] = useState<DrugClass[]>([]);
    const [isLoadingClasses, setIsLoadingClasses] = useState(true);
    const [selectedClass, setSelectedClass] = useState<DrugClass | null>(null);
    const [classSearch, setClassSearch] = useState('');
    const [showClassDropdown, setShowClassDropdown] = useState(false);
    const classDropdownRef = useRef<HTMLDivElement>(null);

    const [selectedFile, setSelectedFile] = useState<File | null>(null);
    const [fileError, setFileError] = useState('');
    const [isDragging, setIsDragging] = useState(false);

    const [isSubmitting, setIsSubmitting] = useState(false);
    const [submitSuccess, setSubmitSuccess] = useState<string | null>(null);
    const [submitError, setSubmitError] = useState('');

    const tr = t();

    useEffect(() => {
        documentService.getDrugClasses()
            .then(res => { if (res.isSuccess) setDrugClasses(res.value); })
            .catch(() => {})
            .finally(() => setIsLoadingClasses(false));
    }, []);

    useEffect(() => {
        const handleClickOutside = (e: MouseEvent) => {
            if (classDropdownRef.current && !classDropdownRef.current.contains(e.target as Node)) {
                setShowClassDropdown(false);
            }
        };
        if (showClassDropdown) document.addEventListener('mousedown', handleClickOutside);
        return () => document.removeEventListener('mousedown', handleClickOutside);
    }, [showClassDropdown]);

    const filteredClasses = drugClasses.filter(dc =>
        dc.name.toLowerCase().includes(classSearch.toLowerCase())
    );

    const handleFileSelect = (file: File | null) => {
        setFileError('');
        if (!file) return;
        if (!file.name.toLowerCase().endsWith('.pdf')) {
            setFileError(tr.documentUpload.pdfOnly);
            return;
        }
        setSelectedFile(file);
    };

    const handleDrop = (e: React.DragEvent) => {
        e.preventDefault();
        setIsDragging(false);
        handleFileSelect(e.dataTransfer.files[0] ?? null);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setDrugNameError('');
        setSubmitError('');

        if (!drugName.trim()) {
            setDrugNameError(tr.errors.required);
            return;
        }
        if (!selectedFile) {
            setFileError(tr.errors.required);
            return;
        }

        setIsSubmitting(true);
        try {
            const response = await documentService.uploadDocument(
                drugName.trim(),
                selectedFile,
                selectedClass?.drugClassId,
            );
            if (response.isSuccess) {
                setSubmitSuccess(response.value.documentId);
            } else {
                setSubmitError(tr.documentUpload.error);
            }
        } catch {
            setSubmitError(tr.documentUpload.error);
        } finally {
            setIsSubmitting(false);
        }
    };

    const handleReset = () => {
        setDrugName('');
        setSelectedClass(null);
        setSelectedFile(null);
        setSubmitSuccess(null);
        setSubmitError('');
        setDrugNameError('');
        setFileError('');
    };

    return (
        <div className="min-h-screen bg-slate-50 flex flex-col">
            <header className="bg-white border-b border-slate-200">
                <div className="max-w-7xl mx-auto px-4 h-12 flex items-center gap-4">
                    <button
                        onClick={() => navigate('/home')}
                        className="mr-auto flex items-center gap-2 text-sm font-semibold text-slate-600 hover:text-blue-600 transition-colors px-3 py-1.5 rounded-lg hover:bg-slate-100"
                    >
                        <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.5" d="M10 19l-7-7m0 0l7-7m-7 7h18" />
                        </svg>
                        {tr.documentUpload.backToHome}
                    </button>
                    <LanguageSwitcher />
                </div>
            </header>

            <main className="flex-1 py-10 px-4">
                <div className="max-w-2xl mx-auto">
                    <div className="mb-8">
                        <h1 className="text-2xl font-bold text-slate-800">{tr.documentUpload.title}</h1>
                        <p className="text-slate-500 mt-1 text-sm">{tr.documentUpload.subtitle}</p>
                    </div>

                    {submitSuccess ? (
                        <div className="bg-white rounded-xl border border-slate-200 p-8 text-center">
                            <div className="w-14 h-14 rounded-full bg-green-100 flex items-center justify-center mx-auto mb-4">
                                <svg className="w-7 h-7 text-green-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M5 13l4 4L19 7" />
                                </svg>
                            </div>
                            <p className="font-semibold text-slate-800 text-lg mb-1">{tr.documentUpload.success}</p>
                            <p className="text-slate-400 text-sm font-mono mb-6">{tr.documentUpload.successId(submitSuccess)}</p>
                            <Button onClick={handleReset} variant="secondary">
                                {tr.documentUpload.uploadAnother}
                            </Button>
                        </div>
                    ) : (
                        <form onSubmit={handleSubmit} noValidate>
                            <div className="bg-white rounded-xl border border-slate-200 p-6 flex flex-col gap-6">

                                {/* Drug Name */}
                                <Input
                                    label={tr.documentUpload.drugName}
                                    placeholder={tr.documentUpload.drugNamePlaceholder}
                                    value={drugName}
                                    onChange={e => { setDrugName(e.target.value); setDrugNameError(''); }}
                                    error={drugNameError}
                                />

                                {/* Drug Class */}
                                <div>
                                    <label className="block text-sm font-medium text-gray-700 mb-1.5">
                                        {tr.documentUpload.drugClass}
                                    </label>
                                    <div className="relative" ref={classDropdownRef}>
                                        <button
                                            type="button"
                                            onClick={() => setShowClassDropdown(v => !v)}
                                            className="w-full px-4 py-3 border border-gray-200 rounded-lg text-base bg-white text-left flex items-center justify-between hover:border-blue-400 focus:outline-none focus:ring-2 focus:ring-blue-500 transition-colors"
                                        >
                                            <span className={selectedClass ? 'text-gray-900' : 'text-gray-400'}>
                                                {isLoadingClasses
                                                    ? tr.documentUpload.loadingClasses
                                                    : selectedClass?.name ?? tr.documentUpload.drugClassPlaceholder}
                                            </span>
                                            <div className="flex items-center gap-2 shrink-0">
                                                {selectedClass && (
                                                    <span
                                                        onClick={e => { e.stopPropagation(); setSelectedClass(null); }}
                                                        className="text-xs text-slate-400 hover:text-slate-600 px-1"
                                                    >
                                                        {tr.documentUpload.clearSelection}
                                                    </span>
                                                )}
                                                <svg className="w-4 h-4 text-gray-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M19 9l-7 7-7-7" />
                                                </svg>
                                            </div>
                                        </button>

                                        {showClassDropdown && (
                                            <div className="absolute top-full left-0 right-0 z-20 bg-white border border-slate-200 rounded-lg shadow-lg mt-1">
                                                <div className="p-2 border-b border-slate-100">
                                                    <input
                                                        type="text"
                                                        autoFocus
                                                        placeholder={tr.documentUpload.drugClassSearch}
                                                        value={classSearch}
                                                        onChange={e => setClassSearch(e.target.value)}
                                                        className="w-full px-3 py-1.5 text-sm border border-slate-200 rounded-md outline-none focus:border-blue-400"
                                                    />
                                                </div>
                                                <div className="flex items-center justify-between px-3 py-1.5 border-b border-slate-50">
                                                    <span className="text-xs text-slate-400">
                                                        {tr.documentUpload.classCount(filteredClasses.length)}
                                                    </span>
                                                </div>
                                                <div className="max-h-52 overflow-y-auto">
                                                    {filteredClasses.length === 0 ? (
                                                        <p className="px-3 py-4 text-sm text-slate-400 text-center">{tr.documentUpload.noClasses}</p>
                                                    ) : (
                                                        filteredClasses.map(dc => (
                                                            <button
                                                                key={dc.drugClassId}
                                                                type="button"
                                                                onClick={() => { setSelectedClass(dc); setShowClassDropdown(false); setClassSearch(''); }}
                                                                className={`w-full text-left px-3 py-2 text-sm transition-colors ${
                                                                    selectedClass?.drugClassId === dc.drugClassId
                                                                        ? 'bg-blue-50 text-blue-700 font-medium'
                                                                        : 'text-slate-700 hover:bg-slate-50'
                                                                }`}
                                                            >
                                                                {dc.name}
                                                            </button>
                                                        ))
                                                    )}
                                                </div>
                                            </div>
                                        )}
                                    </div>
                                </div>

                                {/* File Upload */}
                                <div>
                                    <label className="block text-sm font-medium text-gray-700 mb-1.5">
                                        {tr.documentUpload.file}
                                    </label>
                                    <label
                                        className={`block border-2 border-dashed rounded-lg p-8 text-center cursor-pointer transition-colors ${
                                            isDragging
                                                ? 'border-blue-400 bg-blue-50'
                                                : fileError
                                                ? 'border-red-400 bg-red-50'
                                                : selectedFile
                                                ? 'border-green-400 bg-green-50'
                                                : 'border-slate-300 hover:border-blue-400 hover:bg-slate-50'
                                        }`}
                                        onDragOver={e => { e.preventDefault(); setIsDragging(true); }}
                                        onDragLeave={() => setIsDragging(false)}
                                        onDrop={handleDrop}
                                    >
                                        <input
                                            type="file"
                                            accept=".pdf"
                                            className="hidden"
                                            onChange={e => handleFileSelect(e.target.files?.[0] ?? null)}
                                        />
                                        {selectedFile ? (
                                            <div className="flex flex-col items-center gap-1">
                                                <svg className="w-8 h-8 text-green-500 mb-1" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
                                                </svg>
                                                <p className="font-medium text-slate-700 text-sm">{selectedFile.name}</p>
                                                <p className="text-xs text-slate-400">{(selectedFile.size / 1024).toFixed(1)} KB</p>
                                            </div>
                                        ) : (
                                            <div className="flex flex-col items-center gap-1">
                                                <svg className="w-8 h-8 text-slate-400 mb-1" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M7 16a4 4 0 01-.88-7.903A5 5 0 1115.9 6L16 6a5 5 0 011 9.9M15 13l-3-3m0 0l-3 3m3-3v12" />
                                                </svg>
                                                <p className="text-sm text-slate-600">{tr.documentUpload.dragDrop}</p>
                                                <p className="text-xs text-slate-400">{tr.documentUpload.pdfOnly}</p>
                                            </div>
                                        )}
                                    </label>
                                    {fileError && <p className="text-red-500 text-sm mt-1.5">{fileError}</p>}
                                </div>

                                {submitError && (
                                    <p className="text-red-500 text-sm text-center">{submitError}</p>
                                )}

                                <Button
                                    type="submit"
                                    fullWidth
                                    isLoading={isSubmitting}
                                    disabled={isSubmitting}
                                >
                                    {tr.documentUpload.submit}
                                </Button>
                            </div>
                        </form>
                    )}
                </div>
            </main>
        </div>
    );
}
