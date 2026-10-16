export interface AuditLogDto {
  id: string;
  occurredAt: string;
  actorUserId?: string | null;
  actorEmail?: string | null;
  action: string;
  entityType: string;
  entityId?: string | null;
  requestId: string;
  traceId: string;
  ip?: string | null;
  userAgent?: string | null;
  oldValuesJson?: string | null;
  newValuesJson?: string | null;
  metadataJson?: string | null;
}

export interface AuditLogsPage {
  items?: readonly AuditLogDto[];
  total?: number;
  page?: number;
  pageSize?: number;
}

export interface AuditLogFilters {
  page?: number;
  pageSize?: number;
  entityType?: string | null;
  entityId?: string | null;
  actorUserId?: string | null;
  from?: string | null;
  to?: string | null;
  action?: string | null;
  sortBy?: string | null;
  /**
   * A uniao com `string` anulava os literais: `'asc' | 'desc' | string` colapsa para `string`, e
   * o compilador aceitava qualquer texto como direcao de ordenacao. Restrita aos dois valores
   * reais - `sortFromUrl` ja valida a entrada da URL antes de chegar aqui.
   */
  sortDir?: 'asc' | 'desc' | null;
}

export interface AuditEntityLink {
  label: string;
  commands: readonly string[];
}

const ENTITY_ROUTES: Record<string, (id: string) => AuditEntityLink> = {
  Lead: (id) => ({ label: 'Abrir lead', commands: ['/app/leads', id] }),
  Company: (id) => ({ label: 'Abrir empresa', commands: ['/app/companies', id] }),
  Contact: (id) => ({ label: 'Abrir contato', commands: ['/app/contacts', id] }),
  Opportunity: (id) => ({ label: 'Abrir oportunidade', commands: ['/app/opportunities', id] }),
  Estimate: (id) => ({ label: 'Abrir estimativa', commands: ['/app/estimates', id] }),
  Proposal: (id) => ({ label: 'Abrir proposta', commands: ['/app/proposals', id] }),
  User: (id) => ({ label: 'Abrir usuário', commands: ['/app/users', id] }),
  PricingTemplate: (id) => ({
    label: 'Abrir template de preço',
    commands: ['/app/pricing-templates', id],
  }),
  ServiceCatalogItem: (id) => ({
    label: 'Abrir serviço do catálogo',
    commands: ['/app/service-catalog', id],
  }),
  LaborRole: (id) => ({ label: 'Abrir papel', commands: ['/app/labor-roles', id] }),
  RateCardRate: (id) => ({ label: 'Abrir preço', commands: ['/app/rate-card', id] }),
  OpportunityStage: (id) => ({
    label: 'Abrir etapa',
    commands: ['/app/opportunity-stages', id],
  }),
};

export function auditEntityLink(
  log: Pick<AuditLogDto, 'action' | 'entityType' | 'entityId'>,
): AuditEntityLink | null {
  if (
    log.entityType === 'OpportunityStageCollection' ||
    (log.entityType === 'OpportunityStage' &&
      (log.action === 'OpportunityStageReorder' || !isGuid(log.entityId)))
  ) {
    return { label: 'Abrir etapas', commands: ['/app/opportunity-stages'] };
  }

  if (!log.entityId) {
    return null;
  }

  const build = ENTITY_ROUTES[log.entityType];
  return build ? build(log.entityId) : null;
}

function isGuid(value?: string | null): boolean {
  return Boolean(
    value &&
    /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(value),
  );
}

export function auditActionTone(action: string): 'danger' | 'warning' | 'success' | 'info' {
  const normalized = action.toLowerCase();

  if (
    normalized.includes('delete') ||
    normalized.includes('deactivate') ||
    normalized.includes('discard') ||
    normalized.includes('reject') ||
    normalized.includes('lost') ||
    normalized.includes('anonym')
  ) {
    return 'danger';
  }

  if (
    normalized.includes('update') ||
    normalized.includes('move') ||
    normalized.includes('reset') ||
    normalized.includes('archive')
  ) {
    return 'warning';
  }

  if (
    normalized.includes('create') ||
    normalized.includes('accept') ||
    normalized.includes('approve') ||
    normalized.includes('won')
  ) {
    return 'success';
  }

  return 'info';
}

export function formatAuditJson(value?: string | null): string {
  if (!value) {
    return '';
  }

  try {
    return JSON.stringify(JSON.parse(value), null, 2);
  } catch {
    return value;
  }
}

export function hasAuditJson(log: AuditLogDto): boolean {
  return Boolean(log.metadataJson || log.oldValuesJson || log.newValuesJson);
}
