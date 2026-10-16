import type { AuthUserDto, Capability } from '@core/api/generated';
import { canAll } from '@core/auth/capabilities';

import type { NavigationGroup, NavigationItem } from './navigation.models';

const crm = ['crm.read'] as const satisfies readonly Capability[];

const S =
  'stroke="currentColor" stroke-width="1.35" stroke-linecap="round" stroke-linejoin="round"';
const svg = (body: string) => `<svg viewBox="0 0 20 20" fill="none" ${S}>${body}</svg>`;

const ICONS = {
  communication: svg(
    '<path d="M3.5 6.5a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2h-9a2 2 0 0 1-2-2z"/><path d="M3.8 6.2 10 10.5l6.2-4.3"/>',
  ),
  dashboard: svg(
    '<path d="M3.5 8.5v-4a1 1 0 0 1 1-1h4"/><path d="M11.5 3.5h4a1 1 0 0 1 1 1v4"/><path d="M16.5 11.5v4a1 1 0 0 1-1 1h-4"/><path d="M8.5 16.5h-4a1 1 0 0 1-1-1v-4"/>',
  ),
  myWork: svg(
    '<circle cx="8" cy="7" r="3"/><path d="M3.5 16c0-2.5 2-4.5 4.5-4.5"/><path d="M11.5 12.5l2 2 3.5-4"/>',
  ),
  leads: svg('<path d="M4 4h12l-5 6v4.5l-2.5 1V10z"/>'),
  companies: svg(
    '<path d="M4 17V6.5L10 3l6 3.5V17"/><path d="M3 17h14"/><path d="M7.5 9h.1M12.5 9h.1M7.5 12h.1M12.5 12h.1"/>',
  ),
  contacts: svg(
    '<circle cx="10" cy="7.5" r="3"/><path d="M4.5 16c.8-3 2.8-4.7 5.5-4.7s4.7 1.7 5.5 4.7"/><path d="M4 5h1M4 10h1M4 15h1"/>',
  ),
  opportunities: svg('<circle cx="10" cy="10" r="6.5"/><path d="M10 6.5v3.8l2.5 2.2"/>'),
  pipeline: svg(
    '<path d="M4 5h12M4 10h12M4 15h12"/><circle cx="7" cy="5" r="1.5"/><circle cx="12" cy="10" r="1.5"/><circle cx="9" cy="15" r="1.5"/>',
  ),
  activities: svg(
    '<rect x="3.5" y="4.5" width="13" height="12" rx="2"/><path d="M7 3v3M13 3v3M3.5 8h13"/><path d="M7.5 12l1.7 1.7 3.5-3.7"/>',
  ),
  estimates: svg(
    '<path d="M6 3.5h6l3 3V16a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1V4.5a1 1 0 0 1 1-1z"/><path d="M12 3.5V7h3"/><path d="M8 10h4M8 13h4"/>',
  ),
  proposals: svg(
    '<path d="M6 3.5h6l3 3V16a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1V4.5a1 1 0 0 1 1-1z"/><path d="M12 3.5V7h3"/><path d="M7.5 12l1.6 1.6 3.5-3.8"/>',
  ),
  catalog: svg(
    '<path d="M5 6h10M5 10h10M5 14h10"/><circle cx="3" cy="6" r=".7"/><circle cx="3" cy="10" r=".7"/><circle cx="3" cy="14" r=".7"/>',
  ),
  rateCard: svg(
    '<path d="M10 3H5.5A1.5 1.5 0 0 0 4 4.5V9l7 7 5-5z"/><circle cx="7" cy="6.5" r=".8" fill="currentColor" stroke="none"/>',
  ),
  users: svg(
    '<circle cx="7.5" cy="7" r="2.7"/><path d="M3 16c.9-3 2.7-4.6 4.5-4.6S11.1 13 12 16"/><path d="M12.5 8.5a2.2 2.2 0 1 0 0-4.4"/><path d="M13.2 12c1.7.4 3 1.8 3.5 4"/>',
  ),
  laborRoles: svg(
    '<circle cx="10" cy="6.5" r="2.6"/><path d="M4.8 16c.5-2.8 2.5-4.4 5.2-4.4s4.7 1.6 5.2 4.4"/><path d="M7.6 16h4.8"/>',
  ),
  stages: svg('<path d="M4 4h12l-4.5 5.5V15l-3-1.5v-4z"/>'),
  auditLogs: svg(
    '<rect x="5" y="3.5" width="10" height="13" rx="1.5"/><path d="M8 3.5a2 2 0 0 1 4 0"/><path d="M8 8h4M8 11h4M8 14h2"/>',
  ),
  lgpd: svg(
    '<path d="M10 3.5 4.5 6v4.4c0 3.1 2.2 5.2 5.5 6.1 3.3-.9 5.5-3 5.5-6.1V6z"/><path d="m7.5 10.4 1.7 1.7 3.3-3.7"/>',
  ),
};

/**
 * A navegação do CRM, agrupada por frequência de uso.
 *
 * Quatro grupos, e a ordem é a mensagem:
 *
 *   - **Meu dia** — o que se abre para saber o que fazer agora. O grupo antes se chamava
 *     `Operação` e continha um item chamado `Minha operação`: o nome do grupo e o nome de um
 *     item dentro dele diziam a mesma coisa, e a pessoa tinha de ler os dois para se decidir.
 *   - **Clientes e negócios** — a cadeia comercial na ordem em que ela acontece: lead vira
 *     empresa e contato, que viram oportunidade, que vira estimativa e proposta. Sete itens
 *     seriam muitos numa lista alfabética; ordenados pelo processo, a pessoa acha pelo lugar.
 *   - **Catálogo e configuração** — a base de preços e as referências. Muda algumas vezes por
 *     ano, e antes competia com Propostas dentro de `Comercial`.
 *   - **Administração** — acessos, auditoria e LGPD. Poucas pessoas, quase nunca.
 */
export const MAIN_NAVIGATION: readonly NavigationGroup[] = [
  {
    id: 'operation',
    label: 'Meu dia',
    items: [
      item('Painel', '/app/dashboard', ICONS.dashboard, crm, true),
      item('Minha operação', '/app/my-work', ICONS.myWork, crm),
      item('Atividades', '/app/activities', ICONS.activities, ['activities.read']),
    ],
  },
  {
    id: 'commercial',
    label: 'Clientes e negócios',
    items: [
      item('Leads', '/app/leads', ICONS.leads, ['leads.read']),
      item('Empresas', '/app/companies', ICONS.companies, ['companies.read']),
      item('Contatos', '/app/contacts', ICONS.contacts, ['contacts.read']),
      item(
        'Oportunidades',
        '/app/opportunities',
        ICONS.opportunities,
        ['opportunities.read'],
        true,
      ),
      item('Pipeline', '/app/opportunities/board', ICONS.pipeline, ['opportunities.read']),
      item('Estimativas', '/app/estimates', ICONS.estimates, ['estimates.read']),
      item('Propostas', '/app/proposals', ICONS.proposals, ['proposals.read']),
    ],
  },
  {
    id: 'configuration',
    label: 'Catálogo e configuração',
    items: [
      item('Catálogo de serviços', '/app/service-catalog', ICONS.catalog, ['catalog.read']),
      item('Papéis de trabalho', '/app/labor-roles', ICONS.laborRoles, ['catalog.read']),
      item('Tabela de preços', '/app/rate-card', ICONS.rateCard, ['catalog.read']),
      // Uma entrada só para os cinco catálogos: origem, motivos, categoria e etapa
      // respondem à mesma pergunta administrativa, e cinco itens de menu para a mesma
      // pergunta obrigavam o administrador a adivinhar em qual deles procurar.
      item('Referências comerciais', '/app/reference-catalogs', ICONS.stages, [
        'pipeline-config.read',
      ]),
      // Uma entrada só para templates e automações: a pergunta é "o que o sistema manda em
      // nome da empresa", e ela tem as duas metades.
      item('Comunicação', '/app/communication', ICONS.communication, [
        'communication-templates.read',
      ]),
    ],
  },
  {
    id: 'administration',
    label: 'Administração',
    items: [
      item('Usuários e papéis', '/app/users', ICONS.users, ['users.read']),
      item('Logs de auditoria', '/app/audit-logs', ICONS.auditLogs, ['audit.read']),
      item('LGPD', '/app/lgpd', ICONS.lgpd, ['lgpd.read']),
    ],
  },
];

export function getVisibleNavigationGroups(
  user: AuthUserDto | null | undefined,
): readonly NavigationGroup[] {
  return MAIN_NAVIGATION.map((group) => ({
    ...group,
    items: group.items.filter((navItem) => canAll(user, navItem.capabilities)),
  })).filter((group) => group.items.length > 0);
}

function item(
  label: string,
  route: string,
  icon: string,
  capabilities: NavigationItem['capabilities'],
  exact?: boolean,
): NavigationItem {
  return { label, route, icon, capabilities, exact };
}
