import type { Capability } from '@core/api/generated';

import type { CapabilityScope } from './capabilities';

/**
 * Nome legível de cada capability, agrupado por recurso.
 *
 * Existe para a tela de acesso: `opportunities.move-stage` é o nome do contrato, não uma
 * frase que um administrador leia para decidir se concede o papel. Sem isso, "entender o
 * acesso efetivo" vira ler 57 identificadores em ponto-caso.
 *
 * O catálogo cobre o vocabulário inteiro, e um teste compara com o enum `Capability` do
 * contrato nos dois sentidos — capability nova sem rótulo apareceria crua na tela, e
 * rótulo órfão sobreviveria a uma capability removida.
 */
export interface CapabilityGroup {
  readonly resource: string;
  readonly label: string;
  readonly capabilities: readonly Capability[];
}

export const CAPABILITY_LABELS: Readonly<Record<Capability, string>> = {
  'crm.read': 'Acessar o CRM',
  'search.read': 'Usar a busca global',

  'leads.read': 'Ver leads',
  'leads.read-sensitive': 'Ver dados técnicos de origem (IP, agente, página)',
  'leads.write': 'Criar e editar leads',
  'leads.assign': 'Atribuir responsável',
  'leads.qualify': 'Qualificar lead',
  'leads.merge': 'Consolidar leads duplicados',
  'leads.delete': 'Excluir leads',

  'companies.read': 'Ver empresas',
  'companies.write': 'Criar e editar empresas',
  'companies.merge': 'Consolidar empresas duplicadas',
  'companies.archive': 'Arquivar e desarquivar empresas',

  'contacts.read': 'Ver contatos',
  'contacts.write': 'Criar e editar contatos',
  'contacts.merge': 'Consolidar contatos duplicados',
  'contacts.delete': 'Excluir contatos',

  'opportunities.read': 'Ver oportunidades',
  'opportunities.write': 'Criar e editar oportunidades',
  'opportunities.move-stage': 'Mover etapa no funil',
  'opportunities.close': 'Marcar ganha, perdida ou reabrir',
  'opportunities.delete': 'Excluir oportunidades',

  'activities.read': 'Ver atividades',
  'activities.write': 'Criar e editar atividades',
  'activities.complete': 'Concluir atividades',
  'activities.delete': 'Excluir atividades',

  'estimates.read': 'Ver estimativas',
  'estimates.write': 'Criar e editar estimativas',
  'estimates.approve': 'Aprovar estimativa',
  'estimates.delete': 'Excluir estimativas',

  'proposals.read': 'Ver propostas',
  'proposals.write': 'Criar e editar propostas',
  'proposals.send': 'Enviar proposta ao cliente',
  'proposals.decide': 'Registrar aceite, recusa ou cancelamento',
  'proposals.export': 'Baixar proposta em HTML e PDF',
  'proposals.delete': 'Remover, restaurar e ver propostas fora das listas',

  'attachments.read': 'Ver anexos',
  'attachments.write': 'Anexar documentos',
  'attachments.download': 'Baixar anexos',

  'notes.read': 'Ver notas internas',
  'notes.write': 'Registrar notas internas',
  'timeline.read': 'Ver a timeline comercial',
  'timeline.write': 'Registrar interação na timeline',

  'notifications.read-own': 'Ver as próprias notificações',
  'notifications.manage-own': 'Marcar as próprias notificações como lidas',

  'catalog.read': 'Ver catálogo, cargos e tabela de preços',
  'catalog.write': 'Editar catálogo, cargos e tabela de preços',
  'catalog.delete': 'Excluir itens da tabela de preços',

  'pipeline-config.read': 'Ver referências comerciais: origens, motivos, categorias e etapas',
  'pipeline-config.write': 'Configurar referências comerciais',
  'pipeline-config.delete': 'Excluir referência comercial que nunca foi usada',

  'communication-templates.read': 'Ver os templates de relacionamento e o texto de cada revisão',
  'communication-templates.write': 'Criar, revisar e ativar template de relacionamento',
  'communication-automations.read': 'Ver as regras de automação e o histórico de envio',
  'communication-automations.write': 'Ligar, desligar e ajustar regra de automação',

  'audit.read': 'Consultar a auditoria técnica',

  'lgpd.read': 'Acessar a área de LGPD',
  'lgpd.export': 'Exportar dados de titular',
  'lgpd.anonymize': 'Anonimizar dados de titular',

  'users.read': 'Ver usuários e acessos',
  'users.write': 'Convidar, editar e ativar usuários',
  'users.reset-password': 'Reemitir acesso de um usuário',
  'users.delete': 'Excluir usuários',
};

/** Ordem em que os grupos aparecem: operação comercial primeiro, administração no fim. */
const GROUPS: readonly { resource: string; label: string }[] = [
  { resource: 'crm', label: 'Acesso geral' },
  { resource: 'search', label: 'Acesso geral' },
  { resource: 'leads', label: 'Leads' },
  { resource: 'companies', label: 'Empresas' },
  { resource: 'contacts', label: 'Contatos' },
  { resource: 'opportunities', label: 'Oportunidades' },
  { resource: 'activities', label: 'Atividades' },
  { resource: 'estimates', label: 'Estimativas' },
  { resource: 'proposals', label: 'Propostas' },
  { resource: 'attachments', label: 'Anexos' },
  { resource: 'notes', label: 'Notas e timeline' },
  { resource: 'timeline', label: 'Notas e timeline' },
  { resource: 'notifications', label: 'Notificações' },
  { resource: 'catalog', label: 'Catálogo e preços' },
  { resource: 'pipeline-config', label: 'Referências comerciais' },
  { resource: 'communication-templates', label: 'Comunicação' },
  { resource: 'communication-automations', label: 'Comunicação' },
  { resource: 'audit', label: 'Auditoria' },
  { resource: 'lgpd', label: 'LGPD' },
  { resource: 'users', label: 'Usuários' },
];

function resourceOf(capability: Capability): string {
  return capability.split('.')[0];
}

/**
 * Agrupa as capabilities concedidas para leitura humana, preservando a ordem de `GROUPS`.
 * Grupo sem nenhuma capability concedida não aparece: a tela mostra o que a pessoa pode,
 * não um inventário de tudo o que existe.
 */
export function groupGrantedCapabilities(
  granted: Readonly<Partial<Record<Capability, CapabilityScope>>>,
): readonly CapabilityGroup[] {
  const groups: CapabilityGroup[] = [];

  for (const { resource, label } of GROUPS) {
    const capabilities = (Object.keys(granted) as Capability[])
      .filter((capability) => resourceOf(capability) === resource)
      .sort();

    if (capabilities.length === 0) continue;

    const existing = groups.find((group) => group.label === label);
    if (existing) {
      groups[groups.indexOf(existing)] = {
        ...existing,
        capabilities: [...existing.capabilities, ...capabilities],
      };
      continue;
    }

    groups.push({ resource, label, capabilities });
  }

  return groups;
}

/** Como o escopo aparece ao lado da ação. `all` é o caso comum e não ganha etiqueta. */
export function scopeLabel(scope: CapabilityScope): string | null {
  if (scope === 'mine') return 'somente os próprios registros';
  if (scope === 'team') return 'somente registros do time';
  return null;
}
