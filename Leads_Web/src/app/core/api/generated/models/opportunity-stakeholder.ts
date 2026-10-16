/* eslint-disable */

import { OpportunityStakeholderRole } from '../models/opportunity-stakeholder-role';
export interface OpportunityStakeholder {
  contactEmail?: string | null;
  contactId: string;
  contactName: string;
  contactPhone?: string | null;
  contactTitle?: string | null;
  createdAt: string;
  id: string;

  /**
   * The deal's main interlocutor. At most one per opportunity, enforced by a filtered unique index.
   */
  isPrimary: boolean;
  notes?: string | null;
  opportunityId: string;
  role: OpportunityStakeholderRole;
  updatedAt?: string | null;
}
