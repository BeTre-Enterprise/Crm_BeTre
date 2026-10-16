import { expect, test } from '@playwright/test';

import { loginViaUi } from '../helpers/auth';
import { getE2EConfig, hasE2ECredentials } from '../helpers/e2e-env';

test.describe('auth/login critical flow', { tag: '@critical' }, () => {
  test('redirects protected routes to login when anonymous', async ({ page }) => {
    await page.goto('/app/dashboard');

    await expect(page).toHaveURL(/\/login/);
    await expect(page.getByRole('heading', { name: 'Entrar na plataforma' })).toBeVisible();
  });

  test('shows validation feedback before submitting empty credentials', async ({ page }) => {
    await page.goto('/login');
    await page.getByRole('button', { name: 'Entrar' }).click();

    await expect(page.getByText('Informe um e-mail válido.')).toBeVisible();
    await expect(page.getByText('Informe sua senha.')).toBeVisible();
  });

  test('authenticates and opens the CRM workspace', async ({ page }) => {
    test.skip(!hasE2ECredentials(), 'Requires E2E_EMAIL/E2E_PASSWORD and a reachable backend.');
    const config = getE2EConfig();

    await loginViaUi(page, config);

    const sidebar = page.getByRole('complementary', { name: 'Navegação principal' });

    await expect(page).toHaveURL(/\/app\/dashboard/);
    await expect(sidebar.getByRole('link', { name: 'Painel', exact: true })).toBeVisible();
    await expect(page.getByRole('main').getByRole('heading', { level: 1 })).toBeVisible();

    expect(await page.evaluate(() => localStorage.getItem('betre.crm.accessToken'))).toBeNull();

    await page.reload();
    await expect(page).toHaveURL(/\/app\/dashboard/);
    await expect(sidebar.getByRole('link', { name: 'Painel', exact: true })).toBeVisible();
  });
});
