/* eslint-disable */

import { ActivityDto } from '../models/activity-dto';
export type MyAgendaItemDto = ActivityDto & {
'isOverdue'?: boolean;
'isDueToday'?: boolean;
};

