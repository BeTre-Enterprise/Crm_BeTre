import { expect, test } from '@playwright/test';
import { authenticateWithToken } from '../helpers/auth';
import { E2EApiClient } from '../helpers/e2e-api';
import { getE2EConfig, hasE2ECredentials, uniqueName } from '../helpers/e2e-env';
test.describe('commercial regression coverage', () => {
    test.beforeEach(() => {
        test.skip(!hasE2ECredentials(), 'Requires E2E_EMAIL/E2E_PASSWORD and a reachable backend.');
    });
    test('opens list and detail pages for the main commercial records', async ({ page, request }) => {
        const config = getE2EConfig();
        const api = new E2EApiClient(request, config);
        await api.login();
        await authenticateWithToken(page, api.accessToken);
        const stages = await api.ensureStages(1);
        const lead = await api.createAdminLead(uniqueName('E2E Regression Lead'));
        const company = await api.createCompany(uniqueName('E2E Regression Company'));
        const contact = await api.createContact(company.id, uniqueName('E2E Regression Contact'));
        const opportunity = await api.createOpportunity({
            companyId: company.id,
            contactId: contact.id,
            stageId: stages[0].id,
            title: uniqueName('E2E Regression Opportunity'),
        });
        const activity = await api.createActivity(uniqueName('E2E Regression Activity'), company.id);
        const laborRole = await api.createLaborRole(uniqueName('E2E Regression Role'));
        await api.createRate(laborRole.id);
        const estimate = await api.createEstimate(opportunity.id, laborRole.id);
        const proposal = await api.createProposal(opportunity.id);
        const details = [
            [`/app/leads/${lead.id}`, lead.name ?? 'Lead'],
            [`/app/companies/${company.id}`, company.name ?? 'Empresa'],
            [`/app/contacts/${contact.id}`, contact.name ?? 'Contato'],
            [`/app/opportunities/${opportunity.id}`, opportunity.title ?? 'Oportunidade'],
            [`/app/activities/${activity.id}`, activity.subject ?? 'Atividade'],
            [`/app/estimates/${estimate.id}`, 'Estimativa'],
            [`/app/proposals/${proposal.id}`, 'Proposta #'],
            [`/app/labor-roles/${laborRole.id}`, laborRole.name ?? 'Perfil de trabalho'],
        ] as const;
        for (const [route, expectedText] of details) {
            await page.goto(route);
            await expect(page).toHaveURL(new RegExp(route.replace(/\//g, '\\/')));
            await expect(page.getByText(expectedText).first()).toBeVisible();
        }
    });
});
