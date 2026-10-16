/* eslint-disable */

import { UserDto } from '../models/user-dto';

/**
 * User plus the capabilities their roles grant, with the scope of each.
 */
export interface UserAccessDto {
  capabilities: {
[key: string]: 'mine' | 'team' | 'all';
};
  user: UserDto;
}
