import { useState } from 'react';
import './App.css';

interface SelectedFiles {
    surveyExport: File | null;
    columnMapping: File | null;
}

type UploadStatus =
    | { state: 'idle' }
    | { state: 'sending' }
    | { state: 'received'; fileName: string; sizeBytes: number; message: string }
    | { state: 'failed'; message: string };

function extractErrorMessage(payload: unknown, statusCode: number): string {
    if (typeof payload === 'object' && payload !== null) {
        const fields = payload as Record<string, unknown>;
        if (typeof fields.detail === 'string') {
            return fields.detail;
        }
        if (typeof fields.message === 'string') {
            return fields.message;
        }
    }
    return `Сервер ответил со статусом ${statusCode}`;
}

function formatFileSize(sizeBytes: number): string {
    if (sizeBytes < 1024) {
        return `${sizeBytes} Б`;
    }
    return `${(sizeBytes / 1024).toFixed(1)} КБ`;
}

function App() {
    const [files, setFiles] = useState<SelectedFiles>({
        surveyExport: null,
        columnMapping: null,
    });
    const [uploadStatus, setUploadStatus] = useState<UploadStatus>({ state: 'idle' });

    const hasSurveyExport = files.surveyExport !== null;
    const canProcess = hasSurveyExport;
    const isSending = uploadStatus.state === 'sending';

    function handleSurveyExportChange(event: React.ChangeEvent<HTMLInputElement>) {
        const file = event.target.files?.[0] ?? null;
        setFiles(prev => ({ ...prev, surveyExport: file }));
        setUploadStatus({ state: 'idle' });
    }

    function handleColumnMappingChange(event: React.ChangeEvent<HTMLInputElement>) {
        const file = event.target.files?.[0] ?? null;
        setFiles(prev => ({ ...prev, columnMapping: file }));
    }

    async function handleProcessClick() {
        const surveyFile = files.surveyExport;
        if (surveyFile === null) {
            return;
        }

        setUploadStatus({ state: 'sending' });

        const formData = new FormData();
        formData.append('file', surveyFile);

        try {
            const response = await fetch('/api/reports', {
                method: 'POST',
                body: formData,
            });

            let payload: unknown = null;
            try {
                payload = await response.json();
            } catch {
                payload = null;
            }

            if (!response.ok) {
                setUploadStatus({
                    state: 'failed',
                    message: extractErrorMessage(payload, response.status),
                });
                return;
            }

            const result = payload as { fileName?: string; sizeBytes?: number; message?: string };
            setUploadStatus({
                state: 'received',
                fileName: result.fileName ?? surveyFile.name,
                sizeBytes: result.sizeBytes ?? 0,
                message: result.message ?? 'Файл принят.',
            });
        } catch (error) {
            const message = error instanceof Error ? error.message : 'Неизвестная сетевая ошибка';
            setUploadStatus({ state: 'failed', message });
        }
    }

    function handleDownloadClick() {
        // TODO (Client): скачать готовый .xlsx или открыть JSON-предпросмотр.
        console.log('Download clicked', files);
        alert('Здесь будет скачивание итогового отчёта .xlsx.');
    }

    return (
        <div className="app">
            <header className="app-header">
                <div className="app-header__inner">
                    <a className="app-header__brand" href="/">
                        Feedbacker
                    </a>
                    <nav className="app-header__nav" aria-label="Навигация">
                        <a href="#upload">Загрузка</a>
                        <a href="#actions">Отчёт</a>
                    </nav>
                </div>
            </header>

            <main className="app-main">
                <section className="page-intro">
                    <h1>Отчёты по опросам обратной связи</h1>
                    <p className="page-intro__lead">
                        Загрузите выгрузку студенческого опроса из Google Forms —
                        получите статистику и итоговый отчёт в .xlsx.
                    </p>
                </section>

                <section id="upload" className="panel" aria-labelledby="upload-heading">
                    <h2 id="upload-heading">Файлы</h2>
                    <p className="panel__hint">Поддерживаются форматы .csv и .xlsx</p>

                    <div className="file-field">
                        <label className="file-field__label" htmlFor="survey-export">
                            Выгрузка опроса{' '}
                            <span className="file-field__hint">(обязательно)</span>
                        </label>
                        <input
                            id="survey-export"
                            className="file-field__input"
                            type="file"
                            accept=".csv,.xlsx"
                            onChange={handleSurveyExportChange}
                        />
                        <p className="file-field__status" data-selected={hasSurveyExport}>
                            {hasSurveyExport ? files.surveyExport!.name : 'Файл не выбран'}
                        </p>
                    </div>

                    <div className="file-field">
                        <label className="file-field__label" htmlFor="column-mapping">
                            Шаблон маппинга столбцов{' '}
                            <span className="file-field__hint">(необязательно, .json)</span>
                        </label>
                        <input
                            id="column-mapping"
                            className="file-field__input"
                            type="file"
                            accept=".json"
                            onChange={handleColumnMappingChange}
                        />
                        <p
                            className="file-field__status"
                            data-selected={files.columnMapping !== null}
                        >
                            {files.columnMapping
                                ? files.columnMapping.name
                                : 'Файл не выбран'}
                        </p>
                    </div>
                </section>

                <section id="actions" className="actions" aria-label="Действия">
                    <button
                        type="button"
                        className="button button--primary"
                        disabled={!canProcess || isSending}
                        onClick={handleProcessClick}
                    >
                        {isSending ? 'Отправка…' : 'Рассчитать отчёт'}
                    </button>
                    <button
                        type="button"
                        className="button button--secondary"
                        disabled={!canProcess || isSending}
                        onClick={handleDownloadClick}
                    >
                        Скачать .xlsx
                    </button>
                    {uploadStatus.state !== 'idle' && (
                        <p className="upload-status" data-state={uploadStatus.state} role="status">
                            {uploadStatus.state === 'sending' && 'Отправка файла на сервер…'}
                            {uploadStatus.state === 'received' &&
                                `Флаг OK: ${uploadStatus.fileName} · ${formatFileSize(uploadStatus.sizeBytes)} · ${uploadStatus.message}`}
                            {uploadStatus.state === 'failed' && `Ошибка: ${uploadStatus.message}`}
                        </p>
                    )}
                </section>
            </main>

            <footer className="app-footer">
                <p>Feedbacker — парсинг выгрузок опросов и построение отчётов.</p>
                <p>Загрузка выгрузки уходит на POST /api/reports (заглушка, без расчёта).</p>
            </footer>
        </div>
    );
}

export default App;
