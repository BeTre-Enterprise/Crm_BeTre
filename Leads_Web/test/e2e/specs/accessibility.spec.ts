import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';

import { authenticateWithToken } from '../helpers/auth';
import { E2EApiClient } from '../helpers/e2e-api';
import { getE2EConfig, hasE2ECredentials } from '../helpers/e2e-env';

const WCAG_AA = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

async function audit(page: Page, selector = 'body') {
  return new AxeBuilder({ page }).withTags(WCAG_AA).include(selector).analyze();
}

function blocking(violations: Awaited<ReturnType<typeof audit>>['violations']) {
  return violations
    .filter((violation) => violation.impact === 'critical' || violation.impact === 'serious')
    .map((violation) => ({
      id: violation.id,
      impact: violation.impact,
      help: violation.help,
      nodes: violation.nodes.map((node) => node.target.join(' ')).slice(0, 5),
    }));
}

test.describe('acessibilidade dos fluxos prioritários', () => {
  test('login é auditável sem sessão', async ({ page }) => {
    await page.goto('/login');
    await expect(page.getByRole('heading', { name: 'Entrar na plataforma' })).toBeVisible();

    expect(blocking((await audit(page)).violations)).toEqual([]);
  });

  test.describe('com sessão', () => {
    test.beforeEach(() => {
      test.skip(!hasE2ECredentials(), 'Requires E2E_EMAIL/E2E_PASSWORD and a reachable backend.');
    });

    const routes = [
      ['/app/dashboard', 'Painel'],
      ['/app/leads', 'Leads'],
      ['/app/opportunities', 'Oportunidades'],
      ['/app/opportunities/board', 'Pipeline'],
      ['/app/activities', 'Atividades'],
    ] as const;

    for (const [route, label] of routes) {
      test(`${label} não tem violação crítica ou séria`, async ({ page, request }) => {
        const api = new E2EApiClient(request, getE2EConfig());
        await api.login();
        await authenticateWithToken(page, api.accessToken);

        await page.goto(route);
        await expect(page.getByRole('main')).toBeVisible();

        expect(blocking((await audit(page)).violations)).toEqual([]);
      });
    }

    test('a paleta de comandos abre e fecha pelo teclado, devolvendo o foco', async ({
      page,
      request,
    }) => {
      const api = new E2EApiClient(request, getE2EConfig());
      await api.login();
      await authenticateWithToken(page, api.accessToken);

      await page.goto('/app/dashboard');
      const trigger = page.getByRole('button', { name: 'Abrir busca global' });
      await expect(trigger).toBeVisible();
      await trigger.focus();

      await page.keyboard.press('Control+k');
      const palette = page.getByRole('dialog');
      await expect(palette).toBeVisible();
      expect(blocking((await audit(page, '[role="dialog"]')).violations)).toEqual([]);

      await page.keyboard.press('Escape');
      await expect(palette).toBeHidden();
      await expect(trigger).toBeFocused();
    });

    test('as colunas do funil são alcançáveis pelo teclado', async ({ page, request }) => {
      const api = new E2EApiClient(request, getE2EConfig());
      await api.login();
      await authenticateWithToken(page, api.accessToken);

      await page.goto('/app/opportunities/board');
      await expect(page.getByRole('main')).toBeVisible();

      const firstColumn = page.getByRole('group', { name: /^Oportunidades em / }).first();
      await firstColumn.focus();
      await expect(firstColumn).toBeFocused();
    });
  });
});
