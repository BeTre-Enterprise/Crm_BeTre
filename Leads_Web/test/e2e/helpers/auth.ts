import type { Page } from '@playwright/test';
import { expect } from '@playwright/test';

import { TUTORIAL_VERSION } from '../../../src/app/core/tutorials/tutorial.registry';

import type { E2EConfig } from './e2e-env';

export const ADMIN_CAPABILITIES = [
  'crm.read',
  'search.read',
  'leads.read',
  'leads.read-sensitive',
  'leads.write',
  'leads.assign',
  'leads.qualify',
  'leads.merge',
  'leads.delete',
  'companies.read',
  'companies.write',
  'companies.merge',
  'companies.archive',
  'contacts.read',
  'contacts.write',
  'contacts.merge',
  'contacts.delete',
  'opportunities.read',
  'opportunities.write',
  'opportunities.move-stage',
  'opportunities.close',
  'opportunities.delete',
  'activities.read',
  'activities.write',
  'activities.complete',
  'activities.delete',
  'estimates.read',
  'estimates.write',
  'estimates.approve',
  'estimates.delete',
  'proposals.read',
  'proposals.write',
  'proposals.send',
  'proposals.decide',
  'proposals.export',
  'attachments.read',
  'attachments.write',
  'attachments.download',
  'notes.read',
  'notes.write',
  'timeline.read',
  'timeline.write',
  'notifications.read-own',
  'notifications.manage-own',
  'catalog.read',
  'catalog.write',
  'catalog.delete',
  'pipeline-config.read',
  'pipeline-config.write',
  'audit.read',
  'lgpd.read',
  'lgpd.export',
  'lgpd.anonymize',
  'users.read',
  'users.write',
  'users.reset-password',
  'users.delete',
] as const;

export async function loginViaUi(page: Page, config: E2EConfig): Promise<void> {
  await page.goto('/login');

  await page.getByLabel('E-mail', { exact: true }).fill(config.email);
  await page.getByLabel('Senha', { exact: true }).fill(config.password);
  await page.getByRole('button', { name: 'Entrar' }).click();

  await expect(page.getByRole('complementary', { name: 'Navegação principal' })).toBeVisible();
  await expect(page).toHaveURL(/\/app\/dashboard/);

  await dismissOnboardingTour(page);
}

export async function dismissOnboardingTour(page: Page): Promise<void> {
  const tour = page.getByRole('dialog', { name: 'Sua operação comercial em um só lugar' });
  await expect(tour).toBeVisible();

  await tour.getByRole('button', { name: 'Fechar tutorial' }).click();
  await expect(tour).toBeHidden();
}

const MOCK_SESSION_USER_ID = 'e2e-session-user';

async function skipOnboardingTour(page: Page, userId: string): Promise<void> {
  await page.addInitScript(
    ({ key, version }) => {
      localStorage.setItem(key, JSON.stringify({ lastSeenTutorialVersion: version }));
    },
    { key: `betre:tutorials:${userId}`, version: TUTORIAL_VERSION },
  );
}

export async function authenticateWithToken(page: Page, token: string): Promise<void> {
  await skipOnboardingTour(page, MOCK_SESSION_USER_ID);
  await page.route('**/api/v1/auth/refresh', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        accessToken: token,
        user: {
          id: MOCK_SESSION_USER_ID,
          name: 'E2E Admin',
          email: 'e2e@example.com',
          roles: ['Admin'],
          isActive: true,

          capabilities: Object.fromEntries(ADMIN_CAPABILITIES.map((name) => [name, 'all'])),
        },
      }),
    });
  });
}
