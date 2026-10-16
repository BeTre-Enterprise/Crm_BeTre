export interface E2EConfig {
  readonly appUrl: string;
  readonly apiUrl: string;
  readonly email: string;
  readonly password: string;
}

export function hasE2ECredentials(): boolean {
  const present = Boolean(process.env['E2E_PASSWORD']);
  const required = process.env['E2E_REQUIRED'] === 'true';

  if (!present && required) {
    throw new Error(
      'E2E_REQUIRED está ligado, mas E2E_PASSWORD não foi definida. ' +
        'O gate crítico não pode passar pulando os cenários.',
    );
  }

  return present;
}

export function getE2EConfig(): E2EConfig {
  const password = process.env['E2E_PASSWORD'];
  if (!password) {
    throw new Error(
      'E2E_PASSWORD is required. Set E2E_EMAIL and E2E_PASSWORD for an Admin/Comercial user before running Playwright.',
    );
  }

  return {

    appUrl: process.env['E2E_BASE_URL'] ?? 'http://localhost:4200',
    apiUrl: process.env['E2E_API_URL'] ?? 'http://localhost:5230',
    email: process.env['E2E_EMAIL'] ?? 'admin@betre.local',
    password,
  };
}

export function uniqueName(prefix: string): string {
  return `${prefix} ${new Date().toISOString().replace(/[-:.TZ]/g, '')}`;
}
