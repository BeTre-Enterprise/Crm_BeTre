/* eslint-disable */

import { AuditLogDto } from '../models/audit-log-dto';
export interface PagedAuditLogs {
  items?: Array<AuditLogDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
