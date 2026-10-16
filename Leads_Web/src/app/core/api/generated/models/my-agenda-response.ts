/* eslint-disable */

import { MyAgendaFilter } from '../models/my-agenda-filter';
import { MyAgendaItemDto } from '../models/my-agenda-item-dto';
export interface MyAgendaResponse {
  filter?: MyAgendaFilter;
  generatedAtUtc?: string;
  items?: Array<MyAgendaItemDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
