/* eslint-disable */

import { UserDto } from '../models/user-dto';
export interface PagedUsers {
  items?: Array<UserDto>;
  page?: number;
  pageSize?: number;
  total?: number;
}
