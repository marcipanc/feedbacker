import { useState } from 'react';
import './App.css';

interface SelectedFiles {
    surveyExport: File | null;
    columnMapping: File | null;
}

function App() {
    const [files, setFiles] = useState<SelectedFiles>({
        surveyExport: null,
        columnMapping: null,
    });

    const hasSurveyExport = files.surveyExport !== null;
    const canProcess = hasSurveyExport;

    function handleSurveyExportChange(event: React.ChangeEvent<HTMLInputElement>) {
        const file = event.target.files?.[0] ?? null;
        setFiles(prev => ({ ...prev, surveyExport: file }));
    }

    function handleColumnMappingChange(event: React.ChangeEvent<HTMLInputElement>) {
        const file = event.target.files?.[0] ?? null;
        setFiles(prev => ({ ...prev, columnMapping: file }));
    }

    function handleProcessClick() {
        // TODO (Application/Client): отправить files.surveyExport и files.columnMapping
        // на POST /api/reports, когда бэкенд будет готов.
        console.log('Process clicked', files);
        alert('Бэкенд ещё не подключён — здесь будет запуск расчёта отчёта.');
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
                        disabled={!canProcess}
                        onClick={handleProcessClick}
                    >
                        Рассчитать отчёт
                    </button>
                    <button
                        type="button"
                        className="button button--secondary"
                        disabled={!canProcess}
                        onClick={handleDownloadClick}
                    >
                        Скачать .xlsx
                    </button>
                </section>
            </main>

            <footer className="app-footer">
                <p>Feedbacker — парсинг выгрузок опросов и построение отчётов.</p>
                <p>Страница-заглушка: API пока не подключён.</p>
            </footer>
        </div>
    );
}

export default App;
