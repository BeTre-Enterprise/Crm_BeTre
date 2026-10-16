/* eslint-disable */

import { AuthUserDto } from '../models/auth-user-dto';
export interface LoginResponse {
  accessToken?: string;
  expiresAt?: string;
  user?: AuthUserDto;
}
