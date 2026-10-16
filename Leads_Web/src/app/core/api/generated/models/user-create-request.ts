/* eslint-disable */

/**
 * Access invite. There is no password field on purpose: the invited person sets their own password through a single-use link that expires. Administrators never choose, see or transmit a password.
 */
export interface UserCreateRequest {
  email: string;
  name: string;
  roles: Array<'Admin' | 'GestorComercial' | 'Comercial' | 'Leitura'>;
}
