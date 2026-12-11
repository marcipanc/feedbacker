const USER_ID_HEADER = 'X-User-Id';

export interface Session {
    userId: string;
    username: string;
}

export interface UploadResult {
    reportId: string;
    processedRows: number;
    status: string;
}

export class ApiError extends Error {
    readonly status: number;

    constructor(message: string, status: number) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
    }
}

export function toErrorMessage(error: unknown): string {
    if (error instanceof Error) {
        return error.message;
    }
    return 'Неизвестная ошибка';
}

async function toApiError(response: Response): Promise<ApiError> {
    const payload: unknown = await response.json().catch(() => null);

    if (typeof payload === 'object' && payload !== null) {
        const fields = payload as Record<string, unknown>;
        if (typeof fields.detail === 'string') {
            return new ApiError(fields.detail, response.status);
        }
        if (typeof fields.message === 'string') {
            return new ApiError(fields.message, response.status);
        }
        if (typeof fields.title === 'string') {
            return new ApiError(fields.title, response.status);
        }
    }

    return new ApiError(`Сервер ответил со статусом ${response.status}`, response.status);
}

async function postJson<T>(path: string, body: unknown): Promise<T> {
    const response = await fetch(path, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
    });

    if (!response.ok) {
        throw await toApiError(response);
    }

    return (await response.json()) as T;
}

export async function register(username: string, password: string): Promise<Session> {
    return postJson<Session>('/api/auth/register', { username, password });
}

export async function login(username: string, password: string): Promise<Session> {
    return postJson<Session>('/api/auth/login', { username, password });
}

export async function uploadReport(file: File, userId: string): Promise<UploadResult> {
    const formData = new FormData();
    formData.append('file', file);

    const response = await fetch('/api/reports', {
        method: 'POST',
        headers: { [USER_ID_HEADER]: userId },
        body: formData,
    });

    if (!response.ok) {
        throw await toApiError(response);
    }

    return (await response.json()) as UploadResult;
}

export async function downloadReport(reportId: string, userId: string): Promise<Blob> {
    const response = await fetch(`/api/reports/${reportId}/export`, {
        headers: { [USER_ID_HEADER]: userId },
    });

    if (!response.ok) {
        throw await toApiError(response);
    }

    return await response.blob();
}

export function saveBlobAsFile(blob: Blob, fileName: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
}
