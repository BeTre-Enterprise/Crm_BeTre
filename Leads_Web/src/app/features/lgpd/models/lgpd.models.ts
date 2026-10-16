import type {
  DataSubjectEntityDto,
  DataSubjectExportResponse,
  LgpdAnonymizeCounts,
  LgpdAnonymizeRequest,
  LgpdRetentionPolicyDto,
} from '@core/api/generated';

export type LgpdExportResponse = DataSubjectExportResponse;
export type LgpdDataSubjectEntity = DataSubjectEntityDto;
export type LgpdAnonymizePayload = LgpdAnonymizeRequest;
export type LgpdRetentionPolicy = LgpdRetentionPolicyDto;
export type LgpdCounts = LgpdAnonymizeCounts;

export const LGPD_SCOPE_OPTIONS = [
  {
    key: 'leads',
    label: 'Leads',
    description: 'Dados estruturados de leads capturados ou cadastrados.',
  },
  {
    key: 'contacts',
    label: 'Contatos',
    description: 'Dados pessoais de contatos comerciais.',
  },
  {
    key: 'activities',
    label: 'Atividades',
    description: 'Campos estruturados de atividades vinculadas ao titular.',
  },
] as const;

export type LgpdScopeKey = (typeof LGPD_SCOPE_OPTIONS)[number]['key'];

export function groupEntitiesByType(
  entities: readonly LgpdDataSubjectEntity[] | null | undefined,
): readonly { type: string; entities: readonly LgpdDataSubjectEntity[] }[] {
  const groups = new Map<string, LgpdDataSubjectEntity[]>();

  for (const entity of entities ?? []) {
    const type = entity.entityType ?? 'Unknown';
    groups.set(type, [...(groups.get(type) ?? []), entity]);
  }

  return Array.from(groups.entries()).map(([type, groupedEntities]) => ({
    type,
    entities: groupedEntities,
  }));
}

export function countTotalEntities(response: LgpdExportResponse | null | undefined): number {
  return response?.entities?.length ?? 0;
}

export function totalAnonymized(counts: LgpdCounts | null | undefined): number {
  return (counts?.leads ?? 0) + (counts?.contacts ?? 0) + (counts?.activities ?? 0);
}

export function retentionLabel(policy: LgpdRetentionPolicy): string {
  return `${retentionEntityLabel(policy.entityType)} / ${retentionDataLabel(policy.dataType)}`;
}

export function retentionEntityLabel(entityType: string | null | undefined): string {
  return (
    {
      Activity: 'Atividade',
      Contact: 'Contato',
      Lead: 'Lead',
    }[entityType ?? ''] ??
    entityType ??
    'Entidade'
  );
}

export function retentionDataLabel(dataType: string | null | undefined): string {
  return (
    {
      ClientIpClientUserAgent: 'IP e agente do navegador',
      FreeText: 'Texto livre',
      PersonalContactData: 'Dados pessoais de contato',
    }[dataType ?? ''] ??
    dataType ??
    'Dados'
  );
}

export function retentionActionLabel(action: string | null | undefined): string {
  return (
    {
      ManualAnonymization: 'Anonimização manual',
      ManualAnonymizationWhenScoped: 'Anonimização manual por escopo',
      PurgeStructuredSensitiveFields: 'Limpeza de campos sensíveis',
    }[action ?? ''] ??
    action ??
    '-'
  );
}
