/* eslint-disable */

import { AutomationRuleType } from '../models/automation-rule-type';
export interface AutomationRuleUpsertRequest {
  name: string;
  sendHourLocal: number;
  templateId: string;
  type: AutomationRuleType;
}
