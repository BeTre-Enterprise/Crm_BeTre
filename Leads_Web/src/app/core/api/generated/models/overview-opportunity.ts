/* eslint-disable */

export interface OverviewOpportunity {
  createdAt: string;
  expectedCloseDate?: string | null;
  expectedValue?: number | null;
  id: string;
  ownerUserId?: string | null;
  probability?: number | null;
  stageId: string;
  stageName?: string | null;
  status: string;
  title: string;
}
