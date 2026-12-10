import type { Session } from './api';

const SESSION_KEY = 'feedbacker.session';

export function loadSession(): Session | null {
    try {
        const raw = sessionStorage.getItem(SESSION_KEY);
        if (raw === null) {
            return null;
        }

        const parsed = JSON.parse(raw) as Partial<Session>;
        if (typeof parsed.userId === 'string' && typeof parsed.username === 'string') {
            return { userId: parsed.userId, username: parsed.username };
        }
        return null;
    } catch {
        return null;
    }
}

export function saveSession(session: Session): void {
    sessionStorage.setItem(SESSION_KEY, JSON.stringify(session));
}

export function clearSession(): void {
    sessionStorage.removeItem(SESSION_KEY);
}
