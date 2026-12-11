import { useState, type ChangeEvent, type FormEvent, type MouseEvent } from 'react';
import './App.css';
import {
    ApiError,
    downloadReport,
    login,
    register,
    saveBlobAsFile,
    toErrorMessage,
    uploadReport,
    type Session,
} from './api';
import { clearSession, loadSession, saveSession } from './session';

type AuthMode = 'login' | 'register';
type AuthStatus =
    | { state: 'idle' }
    | { state: 'sending' }
    | { state: 'failed'; message: string };

type UploadStatus =
    | { state: 'idle' }
    | { state: 'sending' }
    | { state: 'received'; reportId: string; processedRows: number; status: string }
    | { state: 'failed'; message: string };

type DownloadStatus =
    | { state: 'idle' }
    | { state: 'loading' }
    | { state: 'failed'; message: string };

function App() {
    const [session, setSession] = useState<Session | null>(loadSession);
    const [authMode, setAuthMode] = useState<AuthMode>('login');
    const [username, setUsername] = useState('');
    const [password, setPassword] = useState('');
    const [authStatus, setAuthStatus] = useState<AuthStatus>({ state: 'idle' });

    const [surveyFile, setSurveyFile] = useState<File | null>(null);
    const [uploadStatus, setUploadStatus] = useState<UploadStatus>({ state: 'idle' });
    const [downloadStatus, setDownloadStatus] = useState<DownloadStatus>({ state: 'idle' });

    const isSending = uploadStatus.state === 'sending';
    const isDownloading = downloadStatus.state === 'loading';
    const reportId = uploadStatus.state === 'received' ? uploadStatus.reportId : null;
    const canProcess = surveyFile !== null && !isSending;
    const canDownload = reportId !== null && !isSending && !isDownloading;

    function logout() {
        clearSession();
        setSession(null);
        setAuthMode('login');
        setAuthStatus({ state: 'idle' });
        setUsername('');
        setPassword('');
        setSurveyFile(null);
        setUploadStatus({ state: 'idle' });
        setDownloadStatus({ state: 'idle' });
    }

    function handleSessionFailure(error: unknown) {
        if (error instanceof ApiError && error.status === 401) {
            logout();
        }
    }

    async function handleAuthSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setAuthStatus({ state: 'sending' });

        try {
            const nextSession =
                authMode === 'login'
                    ? await login(username, password)
                    : await register(username, password);

            saveSession(nextSession);
            setSession(nextSession);
            setUsername('');
            setPassword('');
            setAuthStatus({ state: 'idle' });
        } catch (error) {
            setAuthStatus({ state: 'failed', message: toErrorMessage(error) });
        }
    }

    function switchAuthMode(event: MouseEvent<HTMLAnchorElement>, mode: AuthMode) {
        event.preventDefault();
        setAuthMode(mode);
        setAuthStatus({ state: 'idle' });
        setPassword('');
    }

    function handleSurveyExportChange(event: ChangeEvent<HTMLInputElement>) {
        setSurveyFile(event.target.files?.[0] ?? null);
        setUploadStatus({ state: 'idle' });
        setDownloadStatus({ state: 'idle' });
    }

    async function handleProcessClick() {
        if (surveyFile === null || session === null) {
            return;
        }

        setUploadStatus({ state: 'sending' });
        setDownloadStatus({ state: 'idle' });

        try {
            const result = await uploadReport(surveyFile, session.userId);
            setUploadStatus({
                state: 'received',
                reportId: result.reportId,
                processedRows: result.processedRows,
                status: result.status,
            });
        } catch (error) {
            handleSessionFailure(error);
            setUploadStatus({ state: 'failed', message: toErrorMessage(error) });
        }
    }

    async function handleDownloadClick() {
        if (reportId === null || session === null) {
            return;
        }

        setDownloadStatus({ state: 'loading' });

        try {
            const blob = await downloadReport(reportId, session.userId);
            saveBlobAsFile(blob, `report-${reportId}-statistics.xlsx`);
            setDownloadStatus({ state: 'idle' });
        } catch (error) {
            handleSessionFailure(error);
            setDownloadStatus({ state: 'failed', message: toErrorMessage(error) });
        }
    }

    return (
        <div className="app">
            <header className="app-header">
                <div className="app-header__inner">
                    <a className="app-header__brand" href="/">
                        Feedbacker
                    </a>
                    {session !== null && (
                        <nav className="app-header__nav" aria-label="Навигация">
                            <a href="#upload">Загрузка</a>
                            <a href="#actions">Отчёт</a>
                        </nav>
                    )}
                    {session !== null && (
                        <div className="app-header__user">
                            <span className="app-header__username">{session.username}</span>
                            <button
                                type="button"
                                className="link-button"
                                onClick={logout}
                            >
                                Выйти
                            </button>
                        </div>
                    )}
                </div>
            </header>

            <main className="app-main">
                {session === null ? (
                    <section className="panel auth-panel" aria-labelledby="auth-heading">
                        <h2 id="auth-heading">
                            {authMode === 'login' ? 'Вход' : 'Регистрация'}
                        </h2>
                        <p className="panel__hint">
                            {authMode === 'login'
                                ? 'Войдите, чтобы загружать и скачивать отчёты.'
                                : 'Придумайте username и пароль — сервер выдаст вам личный userId.'}
                        </p>

                        <form className="auth-form" onSubmit={handleAuthSubmit}>
                            <div className="text-field">
                                <label className="text-field__label" htmlFor="auth-username">
                                    Username
                                </label>
                                <input
                                    id="auth-username"
                                    className="text-field__input"
                                    type="text"
                                    value={username}
                                    onChange={event => setUsername(event.target.value)}
                                    autoComplete="username"
                                    minLength={3}
                                    maxLength={64}
                                    required
                                />
                            </div>

                            <div className="text-field">
                                <label className="text-field__label" htmlFor="auth-password">
                                    Пароль
                                </label>
                                <input
                                    id="auth-password"
                                    className="text-field__input"
                                    type="password"
                                    value={password}
                                    onChange={event => setPassword(event.target.value)}
                                    autoComplete={
                                        authMode === 'login'
                                            ? 'current-password'
                                            : 'new-password'
                                    }
                                    minLength={6}
                                    maxLength={128}
                                    required
                                />
                            </div>

                            {authStatus.state === 'failed' && (
                                <p className="upload-status" data-state="failed" role="alert">
                                    Ошибка: {authStatus.message}
                                </p>
                            )}

                            <div className="actions">
                                <button
                                    type="submit"
                                    className="button button--primary"
                                    disabled={authStatus.state === 'sending'}
                                >
                                    {authStatus.state === 'sending'
                                        ? 'Отправка…'
                                        : authMode === 'login'
                                          ? 'Войти'
                                          : 'Зарегистрироваться'}
                                </button>
                            </div>
                        </form>

                        <p className="auth-switch">
                            {authMode === 'login' ? (
                                <>
                                    Нет аккаунта?{' '}
                                    <a
                                        href="#register"
                                        onClick={event => switchAuthMode(event, 'register')}
                                    >
                                        Зарегистрироваться
                                    </a>
                                </>
                            ) : (
                                <>
                                    Уже есть аккаунт?{' '}
                                    <a
                                        href="#login"
                                        onClick={event => switchAuthMode(event, 'login')}
                                    >
                                        Войти
                                    </a>
                                </>
                            )}
                        </p>
                    </section>
                ) : (
                    <>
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
                                <p
                                    className="file-field__status"
                                    data-selected={surveyFile !== null}
                                >
                                    {surveyFile !== null ? surveyFile.name : 'Файл не выбран'}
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
                                {isSending ? 'Отправка…' : 'Рассчитать отчёт'}
                            </button>
                            <button
                                type="button"
                                className="button button--secondary"
                                disabled={!canDownload}
                                onClick={handleDownloadClick}
                            >
                                {isDownloading ? 'Скачивание…' : 'Скачать .xlsx'}
                            </button>

                            {uploadStatus.state !== 'idle' && (
                                <p
                                    className="upload-status"
                                    data-state={uploadStatus.state}
                                    role="status"
                                >
                                    {uploadStatus.state === 'sending' &&
                                        'Отправка файла на сервер…'}
                                    {uploadStatus.state === 'received' &&
                                        `Готово: обработано строк — ${uploadStatus.processedRows}` +
                                            ` · статус: ${uploadStatus.status}` +
                                            ` · отчёт: ${uploadStatus.reportId}`}
                                    {uploadStatus.state === 'failed' &&
                                        `Ошибка: ${uploadStatus.message}`}
                                </p>
                            )}

                            {downloadStatus.state === 'failed' && (
                                <p
                                    className="upload-status"
                                    data-state="failed"
                                    role="status"
                                >
                                    Ошибка скачивания: {downloadStatus.message}
                                </p>
                            )}
                        </section>
                    </>
                )}
            </main>

            <footer className="app-footer">
                <p>Feedbacker — парсинг выгрузок опросов и построение отчётов.</p>
                <p>
                    Авторизация: POST /api/auth/register и /api/auth/login; загрузка
                    отчёта: POST /api/reports; скачивание: GET /api/reports/{'{id}'}/export.
                </p>
            </footer>
        </div>
    );
}

export default App;
