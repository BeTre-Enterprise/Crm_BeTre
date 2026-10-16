import { expect, test } from '@playwright/test';
import { authenticateWithToken } from '../helpers/auth';
import { E2EApiClient } from '../helpers/e2e-api';
import { getE2EConfig, hasE2ECredentials } from '../helpers/e2e-env';
test.describe('authenticated navigation and access control', { tag: '@critical' }, () => {
    test.beforeEach(() => {
        test.skip(!hasE2ECredentials(), 'Requires E2E_EMAIL/E2E_PASSWORD and a reachable backend.');
    });
    test('opens the main CRM workspace areas from an authenticated session', async ({ page, request, }) => {
        const config = getE2EConfig();
        const api = new E2EApiClient(request, config);
        await api.login();
        await authenticateWithToken(page, api.accessToken);
        const sidebar = page.getByRole('complementary', { name: 'Navegação principal' });
        const routes = [
            ['/app/dashboard', 'Painel'],
            ['/app/leads', 'Leads'],
            ['/app/companies', 'Empresas'],
            ['/app/contacts', 'Contatos'],
            ['/app/opportunities', 'Oportunidades'],
            ['/app/opportunities/board', 'Pipeline'],
            ['/app/activities', 'Atividades'],
            ['/app/estimates', 'Estimativas'],
            ['/app/proposals', 'Propostas'],
            ['/app/service-catalog', 'Catálogo de serviços'],
            ['/app/rate-card', 'Tabela de preços'],
        ] as const;
        for (const [route, navLabel] of routes) {
            await page.goto(route);
            await expect(page).toHaveURL(new RegExp(route.replace(/\//g, '\\/')));
            await expect(sidebar.getByRole('link', { name: navLabel, exact: true })).toBeVisible();
            await expect(page.getByRole('main').getByRole('heading', { level: 1 })).toBeVisible();
        }
        for (const route of ['/app/activities/my-agenda', '/app/pricing-templates'] as const) {
            await page.goto(route);
            await expect(page).toHaveURL(new RegExp(route.replace(/\//g, '\\/')));
            await expect(page.getByRole('main').getByRole('heading', { level: 1 })).toBeVisible();
        }
        await page.goto('/app/notifications');
        await expect(page).toHaveURL(/\/app\/notifications/);
        await expect(page.getByRole('heading', { name: 'Notificações' })).toBeVisible();
    });
    test('shows admin/compliance navigation only for an Admin session', async ({ page, request }) => {
        const config = getE2EConfig();
        const api = new E2EApiClient(request, config);
        const login = await api.login();
        test.skip(!login.user?.roles?.includes('Admin'), 'Requires an Admin E2E user.');
        await authenticateWithToken(page, api.accessToken);
        await page.goto('/app/dashboard');
        const sidebar = page.getByRole('complementary', { name: 'Navegação principal' });
        await expect(sidebar.getByRole('link', { name: 'Usuários e papéis' })).toBeVisible();
        await expect(sidebar.getByRole('link', { name: 'Logs de auditoria' })).toBeVisible();
        await expect(sidebar.getByRole('link', { name: 'LGPD' })).toBeVisible();
        await expect(sidebar.getByRole('link', { name: 'Referências comerciais' })).toBeVisible();
    });
});
