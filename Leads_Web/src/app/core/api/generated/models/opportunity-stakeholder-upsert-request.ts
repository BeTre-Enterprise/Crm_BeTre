/* eslint-disable */

import { OpportunityStakeholderRole } from '../models/opportunity-stakeholder-role';
export interface OpportunityStakeholderUpsertRequest {

  /**
   * Must belong to the opportunity's company — a contact from another account is the start of a report crediting the wrong one.
   */
  contactId: string;

  /**
   * Promotes this person and demotes the previous one in the same transaction. In two steps the deal would have two main interlocutors — or none — in the interval the screen reads.
   */
  isPrimary?: boolean;
  notes?: string | null;
  role: OpportunityStakeholderRole;
}
