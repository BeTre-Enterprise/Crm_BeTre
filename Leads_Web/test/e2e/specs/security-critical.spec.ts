import { expect, test } from '@playwright/test';

import { authenticateWithToken } from '../helpers/auth';
import { E2EApiClient } from '../helpers/e2e-api';
import { getE2EConfig, hasE2ECredentials, uniqueName } from '../helpers/e2e-env';

test.describe.configure({ mode: 'serial' });

test.describe('security critical authenticated flows', { tag: '@critical' }, () => {
  test.beforeEach(() => {
    test.skip(!hasE2ECredentials(), 'Requires disposable local/homolog E2E credentials.');
  });

  test('renders sanitized RichText table without CSP violations', async ({ page, request }) => {
    const cspViolations: string[] = [];
    page.on('console', (message) => {
      if (/content security policy/i.test(message.text())) cspViolations.push(message.text());
    });

    const config = getE2EConfig();
    const api = new E2EApiClient(request, config);
    await api.login();
    await authenticateWithToken(page, api.accessToken);

    const stages = await api.ensureStages(1);
    const company = await api.createCompany();
    const opportunity = await api.createOpportunity({
      companyId: company.id,
      stageId: stages[0].id,
      title: uniqueName('E2E RichText Opportunity'),
    });
    const proposal = await api.createProposal(opportunity.id, [
      {
        title: 'Escopo seguro E2E',
        type: 'RichText',
        sortOrder: 1,
        isActive: true,
        content:
          '<h3 onclick="alert(1)">Entregas</h3><table><thead><tr><th>Item</th></tr></thead><tbody><tr><td style="color:red">CRM</td></tr></tbody></table><script>alert(1)</script>',
      },
    ]);

    await page.goto(`/app/proposals/${proposal.id}`);
    await expect(page.getByRole('heading', { name: 'Escopo seguro E2E' })).toBeVisible();
    await expect(page.locator('table').filter({ hasText: 'CRM' })).toBeVisible();
    await expect(page.locator('app-rich-content script')).toHaveCount(0);
    expect(cspViolations).toEqual([]);
  });

  test('deletes a disposable non-Admin user and returns to users list', async ({ page, request }) => {
    const config = getE2EConfig();
    const api = new E2EApiClient(request, config);
    const login = await api.login();
    test.skip(!login.user?.roles?.includes('Admin'), 'Requires an Admin E2E user.');
    await authenticateWithToken(page, api.accessToken);

    const user = await api.createDisposableUser();
    try {
      await page.goto(`/app/users/${user.id}`);
      await page.getByRole('button', { name: 'Excluir', exact: true }).click();
      await page.getByRole('dialog').getByRole('button', { name: 'Excluir', exact: true }).click();
      await expect(page).toHaveURL(/\/app\/users$/);
    } finally {
      await api.deleteUser(user.id);
    }
  });
});
