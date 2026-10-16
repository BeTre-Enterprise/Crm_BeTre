import { expect, test, type Locator, type Page } from '@playwright/test';

import { authenticateWithToken } from '../helpers/auth';
import { E2EApiClient } from '../helpers/e2e-api';
import { getE2EConfig, hasE2ECredentials, uniqueName } from '../helpers/e2e-env';

async function chooseOption(
  scope: Page | Locator,
  triggerSelector: string,
  optionLabel: string,
): Promise<void> {
  await scope.locator(triggerSelector).click();
  const page = 'page' in scope ? (scope as Locator).page() : (scope as Page);
  await page.getByRole('option', { name: optionLabel, exact: false }).first().click();
}

test.describe.configure({ mode: 'serial' });

test.describe('critical commercial flows', { tag: '@critical' }, () => {
  test.beforeEach(() => {
    test.skip(!hasE2ECredentials(), 'Requires E2E_EMAIL/E2E_PASSWORD and a reachable backend.');
  });

  test('qualifies a lead from CRM UI and verifies the resulting opportunity', async ({
    page,
    request,
  }) => {
    const config = getE2EConfig();
    const api = new E2EApiClient(request, config);
    await api.login();
    await authenticateWithToken(page, api.accessToken);

    const lead = await api.createAdminLead();
    const stages = await api.ensureStages(1);
    const opportunityTitle = uniqueName('E2E Qualified Opportunity');

    await page.goto(`/app/leads/${lead.id}`);
    await expect(page.getByRole('heading', { name: lead.name ?? '' })).toBeVisible();

    await page.locator('app-lead-actions').getByRole('button', { name: 'Converter' }).click();

    const wizard = page.getByRole('dialog', { name: 'Converter lead' });
    await expect(wizard).toBeVisible();

    await wizard.getByRole('radio', { name: 'Criar uma nova empresa' }).check();
    await wizard.getByLabel('Nome da nova empresa').fill(uniqueName('E2E Converted Company'));
    await expect(wizard.getByLabel('Abrir uma oportunidade nesta conversão')).toBeChecked();
    await wizard.getByRole('button', { name: 'Continuar' }).click();

    await wizard.getByRole('radio', { name: 'Criar um novo contato' }).check();
    await wizard.getByLabel('Nome do novo contato').fill(uniqueName('E2E Converted Contact'));
    await wizard.getByLabel('E-mail', { exact: true }).fill(`convertido.${Date.now()}@example.com`);
    await wizard.getByRole('button', { name: 'Continuar' }).click();

    await wizard.getByLabel('Título', { exact: true }).fill(opportunityTitle);
    await chooseOption(wizard, '#convert-stage-id', stages[0].name ?? '');
    await wizard.getByLabel('Valor esperado').fill('21000');
    await wizard.getByLabel('Probabilidade (%)').fill('45');
    await wizard.getByRole('button', { name: 'Continuar' }).click();

    await expect(wizard.getByRole('heading', { name: 'Converter lead' })).toBeVisible();
    await wizard.getByRole('button', { name: 'Confirmar conversão' }).click();

    await expect(
      wizard.getByRole('heading', { name: 'O lead virou registro comercial' }),
    ).toBeVisible();
    await expect(wizard.getByText('Oportunidade criada')).toBeVisible();

    await expect
      .poll(async () => api.findOpportunityByTitle(opportunityTitle))
      .toMatchObject({ title: opportunityTitle });
  });

  test('moves an opportunity on the pipeline board', async ({ page, request }) => {
    const config = getE2EConfig();
    const api = new E2EApiClient(request, config);
    await api.login();
    await authenticateWithToken(page, api.accessToken);

    const stages = await api.ensureStages(2);
    const company = await api.createCompany();
    const opportunity = await api.createOpportunity({
      companyId: company.id,
      stageId: stages[0].id,
      title: uniqueName('E2E Pipeline Opportunity'),
    });

    await page.goto('/app/opportunities/board');
    const card = page.locator('app-opportunity-board-card').filter({
      hasText: opportunity.title ?? '',
    });
    await expect(card).toBeVisible();
    await card.getByRole('button', { name: 'Mover' }).click();

    await expect(page.getByRole('dialog')).toContainText('Mover etapa');
    await chooseOption(page, '#move-stage', stages[1].name ?? '');
    await page.getByLabel('Motivo opcional').fill('Movimento validado pelo E2E.');
    await page
      .getByRole('dialog')
      .getByRole('button', { name: /^Mover$/ })
      .click();

    await expect(page.getByRole('dialog')).toBeHidden();
    await expect
      .poll(async () => api.getOpportunity(opportunity.id))
      .toMatchObject({ stageId: stages[1].id });

    const targetColumn = page.locator('app-kanban-column').filter({ hasText: stages[1].name });
    await expect(
      targetColumn
        .locator('app-opportunity-board-card')
        .filter({ hasText: opportunity.title ?? '' }),
    ).toBeVisible();
  });

  test('completes an activity from my agenda', async ({ page, request }) => {
    const config = getE2EConfig();
    const api = new E2EApiClient(request, config);
    await api.login();
    await authenticateWithToken(page, api.accessToken);

    const company = await api.createCompany();
    const subject = uniqueName('E2E Activity');
    const activity = await api.createActivity(subject, company.id);

    await page.goto('/app/activities/my-agenda');
    const card = page.locator('app-activity-card').filter({ hasText: subject }).first();
    await expect(card).toBeVisible();
    await card.getByRole('button', { name: 'Concluir' }).click();

    const confirmation = page.getByRole('dialog', { name: 'Concluir atividade' });
    await expect(confirmation).toBeVisible();

    await confirmation.getByRole('combobox', { name: 'Resultado' }).click();
    await page.getByRole('option', { name: 'Aconteceu como planejado' }).click();
    await confirmation.getByRole('button', { name: 'Concluir', exact: true }).click();
    await expect(confirmation).toBeHidden();

    await expect.poll(async () => api.getActivity(activity.id)).toMatchObject({ status: 'Done' });
    await page.getByRole('button', { name: /Concluídas/i }).click();
    await expect(page.getByRole('heading', { name: subject })).toBeVisible();
  });

  test('creates an estimate context and accepts a proposal, closing the opportunity', async ({
    page,
    request,
  }) => {
    const config = getE2EConfig();
    const api = new E2EApiClient(request, config);
    await api.login();
    await authenticateWithToken(page, api.accessToken);

    const stages = await api.ensureStages(1);
    const company = await api.createCompany();
    const contact = await api.createContact(company.id);
    const opportunity = await api.createOpportunity({
      companyId: company.id,
      contactId: contact.id,
      stageId: stages[0].id,
      title: uniqueName('E2E Closing Opportunity'),
    });
    const laborRole = await api.createLaborRole();
    await api.createRate(laborRole.id);
    await api.createEstimate(opportunity.id, laborRole.id);
    const proposal = await api.createProposal(opportunity.id);

    await page.goto(`/app/proposals/${proposal.id}`);
    await expect(page.getByRole('heading', { name: /Proposta #/ })).toBeVisible();
    await page.getByRole('button', { name: 'Enviar' }).click();
    const sendDialog = page.getByRole('dialog', { name: 'Enviar proposta' });
    await expect(sendDialog).toBeVisible();

    await sendDialog.getByRole('checkbox', { name: contact.email ?? '' }).check();
    await sendDialog.getByRole('button', { name: 'Enviar proposta' }).click();

    const proposalStatus = page
      .locator('section')
      .filter({ has: page.getByRole('heading', { level: 1, name: /Proposta #/ }) })
      .locator('app-proposal-status-badge');
    await expect(proposalStatus).toContainText('Enviada');

    await page.getByRole('button', { name: 'Aceitar' }).click();
    await expect(page.getByRole('dialog')).toContainText('Aceitar proposta');
    await page.getByRole('button', { name: 'Confirmar aceite' }).click();

    await expect(proposalStatus).toContainText('Aceita');
    await expect
      .poll(async () => api.getOpportunity(opportunity.id))
      .toMatchObject({ status: 'Won' });
    await expect(
      page.getByRole('article').filter({ hasText: 'Impacto' }).getByRole('strong'),
    ).toHaveText(/Ganha|Ganho|Won/i);
  });
});
