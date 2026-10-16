import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';

export interface StoredSession {
  readonly accessToken: string;
  readonly userId: string;
  readonly user?: Record<string, unknown>;
  readonly obtainedAt: number;
}

export const SESSION_MAX_AGE_MS = 10 * 60 * 1000;

const SESSION_FILE = join('test-results', '.auth', 'session.json');

export function writeStoredSession(session: StoredSession): void {
  mkdirSync(dirname(SESSION_FILE), { recursive: true });
  writeFileSync(SESSION_FILE, JSON.stringify(session), 'utf-8');
}

export function readStoredSession(): StoredSession | null {
  try {
    const session = JSON.parse(readFileSync(SESSION_FILE, 'utf-8')) as StoredSession;
    if (!session.accessToken) return null;
    if (Date.now() - session.obtainedAt >= SESSION_MAX_AGE_MS) return null;
    return session;
  } catch {

    return null;
  }
}
