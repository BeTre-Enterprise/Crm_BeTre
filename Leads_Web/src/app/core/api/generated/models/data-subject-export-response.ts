/* eslint-disable */

import { DataSubjectEntityDto } from '../models/data-subject-entity-dto';
import { DataSubjectExportSummary } from '../models/data-subject-export-summary';
export interface DataSubjectExportResponse {
  emailSearched?: string;
  entities?: Array<DataSubjectEntityDto>;
  found?: boolean;
  summary?: DataSubjectExportSummary;
}
