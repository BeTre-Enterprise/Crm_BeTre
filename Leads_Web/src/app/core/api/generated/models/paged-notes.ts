/* eslint-disable */

import { NoteDto } from '../models/note-dto';
export interface PagedNotes {
  items?: Array<NoteDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
