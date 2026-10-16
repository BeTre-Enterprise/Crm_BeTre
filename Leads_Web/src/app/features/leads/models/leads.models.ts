import type {
  ApiV1AdminLeadsGet$Params,
  LeadAdminUpsertRequest,
  LeadStatus,
} from '@core/api/generated';

export type LeadListFilters = ApiV1AdminLeadsGet$Params;

export const LEAD_STATUS_OPTIONS: readonly LeadStatus[] = [
  'Created',
  'Emailed',
  'Processed',
  'Discarded',
];

export interface LeadActionDialog {
  readonly type: 'assign' | 'discard' | 'merge' | null;
  readonly title: string;
}

export function leadFormDefaults(): LeadAdminUpsertRequest {
  return {
    name: '',
    email: '',
    message: '',
    consentAccepted: true,
    source: 'Internal',
    lang: 'pt-BR',
    consentVersion: 'internal-ui',
  };
}
