/* eslint-disable */

import { ProposalDto } from '../models/proposal-dto';
export interface PagedProposals {
  items?: Array<ProposalDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
