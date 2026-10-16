export interface OpportunityStageDto {
  id: string;
  name: string;
  description?: string | null;
  sortOrder: number;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface OpportunityStageUpsertRequest {
  name: string;
  description?: string | null;
  sortOrder: number;
  isActive: boolean;
}

export interface ReorderOpportunityStagesRequest {
  stageIds: readonly string[];
}

export function orderStages(
  stages: readonly OpportunityStageDto[],
): readonly OpportunityStageDto[] {
  return [...stages].sort((a, b) => {
    const byOrder = (a.sortOrder ?? 0) - (b.sortOrder ?? 0);
    return byOrder === 0 ? a.name.localeCompare(b.name) : byOrder;
  });
}
