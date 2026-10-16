/* eslint-disable */

export interface AuditLogDto {
  action?: string;
  actorEmail?: string | null;
  actorUserId?: string | null;
  entityId?: string | null;
  entityType?: string;
  id?: string;
  ip?: string | null;
  metadataJson?: string | null;
  newValuesJson?: string | null;
  occurredAt?: string;
  oldValuesJson?: string | null;
  requestId?: string;
  traceId?: string;
  userAgent?: string | null;
}
