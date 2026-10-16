import { request } from '@playwright/test';

import { getE2EConfig, hasE2ECredentials } from './helpers/e2e-env';
import { writeStoredSession } from './helpers/session-file';

interface LoginResponse {
  accessToken?: string;
  user?: { id?: string };
}

export default async function globalSetup(): Promise<void> {
  if (!hasE2ECredentials()) return;

  const config = getE2EConfig();
  const context = await request.newContext();

  try {
    const response = await context.post(`${config.apiUrl}/api/v1/auth/login`, {
      data: { email: config.email, password: config.password },
    });

    if (!response.ok()) {
      throw new Error(
        `Login de preparação falhou (${response.status()}): ${await response.text()}`,
      );
    }

    const body = (await response.json()) as LoginResponse;
    if (!body.accessToken) {
      throw new Error('Login de preparação não devolveu accessToken.');
    }

    writeStoredSession({
      accessToken: body.accessToken,
      userId: body.user?.id ?? '',
      user: body.user as Record<string, unknown> | undefined,
      obtainedAt: Date.now(),
    });
  } finally {
    await context.dispose();
  }
}
