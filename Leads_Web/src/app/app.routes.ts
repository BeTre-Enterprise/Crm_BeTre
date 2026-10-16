import { Routes } from '@angular/router';

import type { Capability } from '@core/api/generated';
import { pageTitle, publicPageTitle } from '@shared/branding/app-branding';

import { authGuard } from './core/guards/auth.guard';
import { capabilityGuard } from './core/guards/capability.guard';
import { AppLayout } from './layouts/app-layout/app-layout';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/pages/login/login').then((component) => component.Login),
    title: pageTitle('Entrar'),
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import('./features/auth/pages/reset-password/reset-password').then(
        (component) => component.ResetPassword,
      ),
    title: pageTitle('Redefinir senha'),
  },
  {
    path: 'about',
    loadComponent: () =>
      import('./features/public-info/pages/about/about').then((component) => component.AboutPage),
    title: pageTitle('Sobre'),
  },
  {
    path: 'forbidden',
    loadComponent: () =>
      import('./features/errors/pages/forbidden/forbidden').then(
        (component) => component.Forbidden,
      ),
    title: pageTitle('Acesso negado'),
  },
  {
    path: 'not-found',
    loadComponent: () =>
      import('./features/errors/pages/not-found/not-found').then((component) => component.NotFound),
    title: pageTitle('Não encontrado'),
  },
  {
    // O endereço que o cliente recebe (`FRONTEND_BASE_URL/p/{token}`). Fora do `AppLayout`:
    // quem abre é uma pessoa de fora, e navegação, busca e menu do CRM não são dela.
    path: 'p/:token',
    loadComponent: () =>
      import('./features/public-proposal/pages/public-proposal/public-proposal').then(
        (component) => component.PublicProposalPage,
      ),
    title: publicPageTitle('Proposta comercial'),
  },
  {
    path: 'public/lead-test',
    loadComponent: () =>
      import('./features/public-lead/pages/public-lead-test/public-lead-test').then(
        (component) => component.PublicLeadTestPage,
      ),
    title: pageTitle('Teste técnico de lead público'),
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'app',
  },
  {
    path: 'app',
    component: AppLayout,
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    data: { breadcrumb: 'App' },
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard',
      },
      {
        path: 'dashboard',
        canActivate: [capabilityGuard],
        loadComponent: () =>
          import('./features/dashboard/pages/dashboard/dashboard').then(
            (component) => component.DashboardPage,
          ),
        title: pageTitle('Painel'),
        data: { breadcrumb: 'Painel', capabilities: ['crm.read'] as Capability[] },
      },
      {
        path: 'my-work',
        canActivate: [capabilityGuard],
        loadComponent: () =>
          import('./features/dashboard/pages/my-work/my-work').then(
            (component) => component.MyWorkPage,
          ),
        title: pageTitle('Minha operação'),
        data: { breadcrumb: 'Minha operação', capabilities: ['crm.read'] as Capability[] },
      },
      {
        path: 'notifications',
        canActivate: [capabilityGuard],
        loadComponent: () =>
          import('./features/notifications/pages/notifications-list/notifications-list').then(
            (component) => component.NotificationsListPage,
          ),
        title: pageTitle('Notificações'),
        data: {
          breadcrumb: 'Notificações',
          capabilities: ['notifications.read-own'] as Capability[],
        },
      },
      {
        path: 'settings',
        canActivate: [capabilityGuard],
        loadComponent: () =>
          import('./features/settings/pages/settings/settings').then(
            (component) => component.SettingsPage,
          ),
        title: pageTitle('Configurações'),
        data: {
          breadcrumb: 'Configurações',
          capabilities: ['crm.read'] as Capability[],
        },
      },
      {
        path: 'profile',
        canActivate: [capabilityGuard],
        loadComponent: () =>
          import('./features/profile/pages/profile/profile').then(
            (component) => component.ProfilePage,
          ),
        title: pageTitle('Meu perfil'),
        data: {
          breadcrumb: 'Meu perfil',
          capabilities: ['crm.read'] as Capability[],
        },
      },
      {
        path: 'leads',
        canActivate: [capabilityGuard],
        title: pageTitle('Leads'),
        data: { breadcrumb: 'Leads', capabilities: ['leads.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/leads/pages/leads-list/leads-list').then(
                (component) => component.LeadsListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/leads/pages/lead-form/lead-form').then(
                (component) => component.LeadFormPage,
              ),
            title: pageTitle('Novo lead'),
            data: { breadcrumb: 'Novo lead', capabilities: ['leads.write'] as Capability[] },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/leads/pages/lead-detail/lead-detail').then(
                (component) => component.LeadDetailPage,
              ),
            title: pageTitle('Detalhe do lead'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/leads/pages/lead-form/lead-form').then(
                (component) => component.LeadFormPage,
              ),
            title: pageTitle('Editar lead'),
            data: { breadcrumb: 'Editar lead', capabilities: ['leads.write'] as Capability[] },
          },
        ],
      },
      {
        path: 'companies',
        canActivate: [capabilityGuard],
        title: pageTitle('Empresas'),
        data: { breadcrumb: 'Empresas', capabilities: ['companies.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/companies/pages/companies-list/companies-list').then(
                (component) => component.CompaniesListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/companies/pages/company-form/company-form').then(
                (component) => component.CompanyFormPage,
              ),
            title: pageTitle('Nova empresa'),
            data: { breadcrumb: 'Nova empresa', capabilities: ['companies.write'] as Capability[] },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/companies/pages/company-detail/company-detail').then(
                (component) => component.CompanyDetailPage,
              ),
            title: pageTitle('Detalhe da empresa'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/companies/pages/company-form/company-form').then(
                (component) => component.CompanyFormPage,
              ),
            title: pageTitle('Editar empresa'),
            data: {
              breadcrumb: 'Editar empresa',
              capabilities: ['companies.write'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'contacts',
        canActivate: [capabilityGuard],
        title: pageTitle('Contatos'),
        data: { breadcrumb: 'Contatos', capabilities: ['contacts.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/contacts/pages/contacts-list/contacts-list').then(
                (component) => component.ContactsListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/contacts/pages/contact-form/contact-form').then(
                (component) => component.ContactFormPage,
              ),
            title: pageTitle('Novo contato'),
            data: { breadcrumb: 'Novo contato', capabilities: ['contacts.write'] as Capability[] },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/contacts/pages/contact-detail/contact-detail').then(
                (component) => component.ContactDetailPage,
              ),
            title: pageTitle('Detalhe do contato'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/contacts/pages/contact-form/contact-form').then(
                (component) => component.ContactFormPage,
              ),
            title: pageTitle('Editar contato'),
            data: {
              breadcrumb: 'Editar contato',
              capabilities: ['contacts.write'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'opportunities',
        canActivate: [capabilityGuard],
        title: pageTitle('Oportunidades'),
        data: {
          breadcrumb: 'Oportunidades',
          capabilities: ['opportunities.read'] as Capability[],
        },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/opportunities/pages/opportunities-list/opportunities-list').then(
                (component) => component.OpportunitiesListPage,
              ),
          },
          {
            path: 'board',
            loadComponent: () =>
              import('./features/opportunities/pages/opportunities-board/opportunities-board').then(
                (component) => component.OpportunitiesBoardPage,
              ),
            title: pageTitle('Board do pipeline'),
            data: { breadcrumb: 'Board do pipeline' },
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/opportunities/pages/opportunity-form/opportunity-form').then(
                (component) => component.OpportunityFormPage,
              ),
            title: pageTitle('Nova oportunidade'),
            data: {
              breadcrumb: 'Nova oportunidade',
              capabilities: ['opportunities.write'] as Capability[],
            },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/opportunities/pages/opportunity-detail/opportunity-detail').then(
                (component) => component.OpportunityDetailPage,
              ),
            title: pageTitle('Detalhe da oportunidade'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/opportunities/pages/opportunity-form/opportunity-form').then(
                (component) => component.OpportunityFormPage,
              ),
            title: pageTitle('Editar oportunidade'),
            data: {
              breadcrumb: 'Editar oportunidade',
              capabilities: ['opportunities.write'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'activities',
        canActivate: [capabilityGuard],
        title: pageTitle('Agenda'),
        data: { breadcrumb: 'Atividades', capabilities: ['activities.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/activities/pages/activities-list/activities-list').then(
                (component) => component.ActivitiesListPage,
              ),
          },
          {
            path: 'my-agenda',
            loadComponent: () =>
              import('./features/activities/pages/my-agenda/my-agenda').then(
                (component) => component.MyAgendaPage,
              ),
            title: pageTitle('Minha agenda'),
            data: { breadcrumb: 'Minha agenda' },
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/activities/pages/activity-form/activity-form').then(
                (component) => component.ActivityFormPage,
              ),
            title: pageTitle('Nova atividade'),
            data: { breadcrumb: 'Criar', capabilities: ['activities.write'] as Capability[] },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/activities/pages/activity-detail/activity-detail').then(
                (component) => component.ActivityDetailPage,
              ),
            title: pageTitle('Detalhe da atividade'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/activities/pages/activity-form/activity-form').then(
                (component) => component.ActivityFormPage,
              ),
            title: pageTitle('Editar atividade'),
            data: { breadcrumb: 'Editar', capabilities: ['activities.write'] as Capability[] },
          },
        ],
      },
      {
        path: 'estimates',
        canActivate: [capabilityGuard],
        title: pageTitle('Estimativas'),
        data: { breadcrumb: 'Estimativas', capabilities: ['estimates.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/estimates/pages/estimates-list/estimates-list').then(
                (component) => component.EstimatesListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/estimates/pages/estimate-form/estimate-form').then(
                (component) => component.EstimateFormPage,
              ),
            title: pageTitle('Nova estimativa'),
            data: {
              breadcrumb: 'Nova estimativa',
              capabilities: ['estimates.write'] as Capability[],
            },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/estimates/pages/estimate-detail/estimate-detail').then(
                (component) => component.EstimateDetailPage,
              ),
            title: pageTitle('Detalhe da estimativa'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/estimates/pages/estimate-form/estimate-form').then(
                (component) => component.EstimateFormPage,
              ),
            title: pageTitle('Editar estimativa'),
            data: {
              breadcrumb: 'Editar estimativa',
              capabilities: ['estimates.write'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'proposals',
        canActivate: [capabilityGuard],
        title: pageTitle('Propostas'),
        data: { breadcrumb: 'Propostas', capabilities: ['proposals.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/proposals/pages/proposals-list/proposals-list').then(
                (component) => component.ProposalsListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/proposals/pages/proposal-form/proposal-form').then(
                (component) => component.ProposalFormPage,
              ),
            title: pageTitle('Nova proposta'),
            data: {
              breadcrumb: 'Nova proposta',
              capabilities: ['proposals.write'] as Capability[],
            },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/proposals/pages/proposal-detail/proposal-detail').then(
                (component) => component.ProposalDetailPage,
              ),
            title: pageTitle('Detalhe da proposta'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/proposals/pages/proposal-form/proposal-form').then(
                (component) => component.ProposalFormPage,
              ),
            title: pageTitle('Editar proposta'),
            data: {
              breadcrumb: 'Editar proposta',
              capabilities: ['proposals.write'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'pricing-templates',
        canActivate: [capabilityGuard],
        title: pageTitle('Templates de preço'),
        data: {
          breadcrumb: 'Templates de preço',
          capabilities: ['catalog.read'] as Capability[],
        },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/pricing-templates/pages/pricing-templates-list/pricing-templates-list').then(
                (component) => component.PricingTemplatesListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/pricing-templates/pages/pricing-template-form-page/pricing-template-form-page').then(
                (component) => component.PricingTemplateFormPage,
              ),
            title: pageTitle('Novo template de preço'),
            data: {
              breadcrumb: 'Novo template de preço',
              capabilities: ['catalog.write'] as Capability[],
            },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/pricing-templates/pages/pricing-template-detail/pricing-template-detail').then(
                (component) => component.PricingTemplateDetailPage,
              ),
            title: pageTitle('Detalhe do template de preço'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/pricing-templates/pages/pricing-template-form-page/pricing-template-form-page').then(
                (component) => component.PricingTemplateFormPage,
              ),
            title: pageTitle('Editar template de preço'),
            data: {
              breadcrumb: 'Editar template de preço',
              capabilities: ['catalog.write'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'service-catalog',
        canActivate: [capabilityGuard],
        title: pageTitle('Catálogo de serviços'),
        data: {
          breadcrumb: 'Catálogo de serviços',
          capabilities: ['catalog.read'] as Capability[],
        },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/service-catalog/pages/service-catalog-list/service-catalog-list').then(
                (component) => component.ServiceCatalogListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/service-catalog/pages/service-catalog-form-page/service-catalog-form-page').then(
                (component) => component.ServiceCatalogFormPage,
              ),
            title: pageTitle('Novo item do catálogo'),
            data: {
              breadcrumb: 'Novo item',
              capabilities: ['catalog.write'] as Capability[],
            },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/service-catalog/pages/service-catalog-detail/service-catalog-detail').then(
                (component) => component.ServiceCatalogDetailPage,
              ),
            title: pageTitle('Detalhe do catálogo de serviços'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/service-catalog/pages/service-catalog-form-page/service-catalog-form-page').then(
                (component) => component.ServiceCatalogFormPage,
              ),
            title: pageTitle('Editar item do catálogo'),
            data: {
              breadcrumb: 'Editar item',
              capabilities: ['catalog.write'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'labor-roles',
        canActivate: [capabilityGuard],
        title: pageTitle('Cargos'),
        data: {
          breadcrumb: 'Cargos',
          capabilities: ['catalog.read'] as Capability[],
        },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/rate-card/pages/labor-roles-list/labor-roles-list').then(
                (component) => component.LaborRolesListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/rate-card/pages/labor-role-form-page/labor-role-form-page').then(
                (component) => component.LaborRoleFormPage,
              ),
            title: pageTitle('Novo cargo'),
            data: { breadcrumb: 'Novo papel', capabilities: ['catalog.write'] as Capability[] },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/rate-card/pages/labor-role-detail/labor-role-detail').then(
                (component) => component.LaborRoleDetailPage,
              ),
            title: pageTitle('Detalhe do cargo'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/rate-card/pages/labor-role-form-page/labor-role-form-page').then(
                (component) => component.LaborRoleFormPage,
              ),
            title: pageTitle('Editar cargo'),
            data: { breadcrumb: 'Editar papel', capabilities: ['catalog.write'] as Capability[] },
          },
        ],
      },
      {
        path: 'rate-card',
        canActivate: [capabilityGuard],
        title: pageTitle('Tabela de preços'),
        data: {
          breadcrumb: 'Tabela de preços',
          capabilities: ['catalog.read'] as Capability[],
        },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/rate-card/pages/rate-card-list/rate-card-list').then(
                (component) => component.RateCardListPage,
              ),
          },
          {
            path: 'new',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/rate-card/pages/rate-card-form-page/rate-card-form-page').then(
                (component) => component.RateCardFormPage,
              ),
            title: pageTitle('Novo preço'),
            data: { breadcrumb: 'Novo preço', capabilities: ['catalog.write'] as Capability[] },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/rate-card/pages/rate-card-detail/rate-card-detail').then(
                (component) => component.RateCardDetailPage,
              ),
            title: pageTitle('Detalhe do preço'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            canActivate: [capabilityGuard],
            loadComponent: () =>
              import('./features/rate-card/pages/rate-card-form-page/rate-card-form-page').then(
                (component) => component.RateCardFormPage,
              ),
            title: pageTitle('Editar preço'),
            data: { breadcrumb: 'Editar preço', capabilities: ['catalog.write'] as Capability[] },
          },
        ],
      },
      {
        path: 'users',
        canActivate: [capabilityGuard],
        title: pageTitle('Usuários'),
        data: { breadcrumb: 'Usuários', capabilities: ['users.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/admin-users/pages/users-list/users-list').then(
                (component) => component.UsersListPage,
              ),
          },
          {
            path: 'new',
            loadComponent: () =>
              import('./features/admin-users/pages/user-form-page/user-form-page').then(
                (component) => component.UserFormPage,
              ),
            title: pageTitle('Convidar usuário'),
            data: { breadcrumb: 'Convidar', capabilities: ['users.write'] as Capability[] },
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/admin-users/pages/user-detail/user-detail').then(
                (component) => component.UserDetailPage,
              ),
            title: pageTitle('Detalhe do usuário'),
            data: { breadcrumb: 'Detalhe' },
          },
          {
            path: ':id/edit',
            loadComponent: () =>
              import('./features/admin-users/pages/user-form-page/user-form-page').then(
                (component) => component.UserFormPage,
              ),
            title: pageTitle('Editar usuário'),
            data: { breadcrumb: 'Editar usuário', capabilities: ['users.write'] as Capability[] },
          },
        ],
      },
      {
        // Origem, motivos, categoria e etapa em uma tela só: os cinco respondem à mesma
        // pergunta administrativa, e antes cada um tinha uma tela diferente ou nenhuma.
        path: 'reference-catalogs',
        canActivate: [capabilityGuard],
        title: pageTitle('Referências comerciais'),
        data: {
          breadcrumb: 'Referências comerciais',
          capabilities: ['pipeline-config.read'] as Capability[],
        },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'commercial-sources' },
          {
            path: ':catalog',
            loadComponent: () =>
              import('./features/admin-reference-catalogs/pages/reference-catalog-page/reference-catalog-page').then(
                (component) => component.ReferenceCatalogPage,
              ),
          },
        ],
      },
      // Rotas antigas continuam funcionando: link salvo, favorito e registro de auditoria
      // apontam para elas, e um 404 aqui parece sistema quebrado, não tela renomeada.
      {
        path: 'opportunity-categories',
        pathMatch: 'full',
        redirectTo: 'reference-catalogs/opportunity-categories',
      },
      {
        path: 'opportunity-stages',
        canActivate: [capabilityGuard],
        title: pageTitle('Etapas do funil'),
        data: {
          breadcrumb: 'Etapas do funil',
          capabilities: ['pipeline-config.read'] as Capability[],
        },
        children: [
          { path: '', pathMatch: 'full', redirectTo: '/app/reference-catalogs/opportunity-stages' },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/admin-opportunity-stages/pages/opportunity-stage-detail/opportunity-stage-detail').then(
                (component) => component.OpportunityStageDetailPage,
              ),
            title: pageTitle('Detalhe da etapa do funil'),
            data: {
              breadcrumb: 'Detalhe',
              capabilities: ['pipeline-config.read'] as Capability[],
            },
          },
        ],
      },
      {
        // Templates e automações juntos numa área só: a pergunta que traz alguém aqui é "o que
        // o sistema manda em nome da empresa", e a resposta tem as duas metades.
        path: 'communication',
        canActivate: [capabilityGuard],
        title: pageTitle('Comunicação'),
        data: {
          breadcrumb: 'Comunicação',
          capabilities: ['communication-templates.read'] as Capability[],
        },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'automations' },
          {
            path: 'automations',
            loadComponent: () =>
              import('./features/communication/pages/automations/automations').then(
                (component) => component.CommunicationAutomationsPage,
              ),
            title: pageTitle('Automações de relacionamento'),
            data: {
              breadcrumb: 'Automações',
              capabilities: ['communication-automations.read'] as Capability[],
            },
          },
          {
            path: 'templates',
            loadComponent: () =>
              import('./features/communication/pages/templates-list/templates-list').then(
                (component) => component.CommunicationTemplatesPage,
              ),
            title: pageTitle('Templates de relacionamento'),
            data: {
              breadcrumb: 'Templates',
              capabilities: ['communication-templates.read'] as Capability[],
            },
          },
          {
            path: 'templates/:id',
            loadComponent: () =>
              import('./features/communication/pages/template-detail/template-detail').then(
                (component) => component.CommunicationTemplateDetailPage,
              ),
            title: pageTitle('Template de relacionamento'),
            data: {
              breadcrumb: 'Detalhe',
              capabilities: ['communication-templates.read'] as Capability[],
            },
          },
        ],
      },
      {
        path: 'audit-logs',
        canActivate: [capabilityGuard],
        title: pageTitle('Logs de auditoria'),
        data: { breadcrumb: 'Logs de auditoria', capabilities: ['audit.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/audit/pages/audit-logs-list/audit-logs-list').then(
                (component) => component.AuditLogsListPage,
              ),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/audit/pages/audit-log-detail/audit-log-detail').then(
                (component) => component.AuditLogDetailPage,
              ),
            title: pageTitle('Detalhe do log de auditoria'),
            data: { breadcrumb: 'Detalhe', capabilities: ['audit.read'] as Capability[] },
          },
        ],
      },
      {
        path: 'lgpd',
        canActivate: [capabilityGuard],
        title: pageTitle('LGPD'),
        data: { breadcrumb: 'LGPD', capabilities: ['lgpd.read'] as Capability[] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/lgpd/pages/lgpd-export/lgpd-export').then(
                (component) => component.LgpdExportPage,
              ),
          },
          {
            path: 'anonymize',
            loadComponent: () =>
              import('./features/lgpd/pages/lgpd-anonymize/lgpd-anonymize').then(
                (component) => component.LgpdAnonymizePage,
              ),
            title: pageTitle('Anonimização LGPD'),
            data: { breadcrumb: 'Anonimização', capabilities: ['lgpd.anonymize'] as Capability[] },
          },
          {
            path: 'retention-policies',
            loadComponent: () =>
              import('./features/lgpd/pages/lgpd-retention-policies/lgpd-retention-policies').then(
                (component) => component.LgpdRetentionPoliciesPage,
              ),
            title: pageTitle('Retenção LGPD'),
            data: { breadcrumb: 'Retenção', capabilities: ['lgpd.read'] as Capability[] },
          },
        ],
      },
    ],
  },
  {
    path: '**',
    redirectTo: 'not-found',
  },
];
