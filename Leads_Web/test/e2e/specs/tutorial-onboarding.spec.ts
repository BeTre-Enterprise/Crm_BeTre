import { expect, test, type Page } from '@playwright/test';

import { ADMIN_CAPABILITIES } from '../helpers/auth';

const user = {
  id: 'tutorial-e2e-user',
  name: 'Marina Ribeiro',
  email: 'marina@betre.com.br',
  isActive: true,
  roles: ['Admin'],
  capabilities: Object.fromEntries(ADMIN_CAPABILITIES.map((name) => [name, 'all'])),
};

async function mockApi(page: Page): Promise<void> {
  await page.route('**/api/v1/**', async (route) => {
    const url = route.request().url();

    if (url.includes('/auth/refresh')) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ accessToken: 'tutorial-e2e-token', user }),
      });
      return;
    }

    if (url.includes('/auth/me')) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(user),
      });
      return;
    }

    if (url.includes('/notifications/unread')) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ total: 0, items: [] }),
      });
      return;
    }

    if (url.includes('/notifications')) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ items: [], total: 0, page: 1, pageSize: 20 }),
      });
      return;
    }

    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({ items: [], total: 0 }),
    });
  });
}

async function prepareAuthenticatedUser(page: Page): Promise<void> {
  await page.addInitScript(
    ({ tutorialKey }) => {
      if (!sessionStorage.getItem('betre:tutorials:e2e-prepared')) {
        localStorage.removeItem(tutorialKey);
        sessionStorage.setItem('betre:tutorials:e2e-prepared', 'true');
      }
    },
    {
      tutorialKey: `betre:tutorials:${user.id}`,
    },
  );
  await mockApi(page);
}

test.describe('Tutorial e onboarding', () => {
  test('abre no primeiro acesso, conclui e pode ser reaberto pelo header', async ({ page }) => {
    await prepareAuthenticatedUser(page);
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto('/app/dashboard');

    const dialog = page.locator('app-tutorial-hub [role="dialog"]').first();
    await expect(dialog).toBeVisible();
    await expect(
      dialog.getByRole('heading', { name: /Sua operação comercial em um só lugar/i }),
    ).toBeVisible();

    await expect(dialog.getByText(/^1 de \d+$/)).toBeVisible();

    await page.screenshot({
      path: 'test-results/tutorial-onboarding-desktop.png',
      fullPage: true,
    });

    await dialog.getByRole('button', { name: 'Próximo' }).click();
    await expect(dialog.getByText(/^2 de \d+$/)).toBeVisible();
    await expect(dialog).not.toHaveClass(/tutorial__panel--positioning/);
    await expect(page.locator('.tutorial__spotlight')).toBeVisible();
    await expect(page.locator('.tutorial__dismiss-layer')).toHaveCSS(
      'background-color',
      'rgba(0, 0, 0, 0)',
    );
    await page.screenshot({
      path: 'test-results/tutorial-spotlight-desktop.png',
      fullPage: true,
    });

    await page.locator('.tutorial__dismiss-layer').click({ position: { x: 720, y: 760 } });
    await expect(dialog).toBeHidden();
    await page.getByRole('button', { name: 'Abrir tutoriais e ajuda' }).click();
    const reopenedLibrary = page.getByRole('dialog', { name: 'Tutoriais do BeTre' });
    await reopenedLibrary.getByRole('button', { name: 'Tour geral' }).click();
    const counter = dialog.getByText(/^\d+ de \d+$/);
    await expect(counter).toHaveText(/^1 de \d+$/);

    const total = Number(/de (\d+)/.exec((await counter.textContent()) ?? '')?.[1]);
    expect(total).toBeGreaterThan(1);

    for (let step = 1; step < total; step += 1) {
      await dialog.getByRole('button', { name: 'Próximo' }).click();
      await expect(counter).toHaveText(`${step + 1} de ${total}`);
    }

    await dialog.getByRole('button', { name: 'Começar a usar' }).click();
    await expect(dialog).toBeHidden();

    await page.reload();
    await expect(dialog).toBeHidden();

    await page.getByRole('button', { name: 'Abrir tutoriais e ajuda' }).click();
    const library = page.getByRole('dialog', { name: 'Tutoriais do BeTre' });
    await expect(library).toBeVisible();
    const lastTutorial = library.getByRole('button', { name: /Meu perfil/ });
    await lastTutorial.scrollIntoViewIfNeeded();
    await expect(lastTutorial).toBeVisible();

    await library.getByRole('button', { name: 'Tour desta tela' }).click();
    await expect(
      page.getByRole('dialog', {
        name: /Aqui você acompanha a saúde da operação comercial/i,
      }),
    ).toBeVisible();
  });

  test('mantém o guia legível e navegável no mobile', async ({ page }) => {
    await prepareAuthenticatedUser(page);
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/app/dashboard');

    const dialog = page.locator('app-tutorial-hub [role="dialog"]').first();
    await expect(dialog).toBeVisible();
    await expect(
      dialog.getByRole('heading', { name: /Sua operação comercial em um só lugar/i }),
    ).toBeVisible();
    await expect(dialog).toBeInViewport();
    await expect(dialog.getByRole('button', { name: 'Próximo' })).toBeVisible();
    await expect(dialog.getByRole('button', { name: 'Pular' })).toBeVisible();

    await page.screenshot({
      path: 'test-results/tutorial-onboarding-mobile.png',
      fullPage: true,
    });

    await dialog.getByRole('button', { name: 'Próximo' }).click();
    await expect(dialog.getByText(/^2 de \d+$/)).toBeVisible();
    await expect(dialog).toBeInViewport();
  });
});
