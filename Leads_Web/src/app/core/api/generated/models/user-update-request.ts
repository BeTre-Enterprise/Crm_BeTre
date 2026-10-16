/* eslint-disable */

export interface UserUpdateRequest {
  email: string;
  name: string;
  roles: Array<'Admin' | 'GestorComercial' | 'Comercial' | 'Leitura'>;
}
