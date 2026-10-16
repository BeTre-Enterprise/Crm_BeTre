/* eslint-disable */

export interface UserDto {
  createdAt: string;
  email: string;
  id: string;
  isActive: boolean;
  name: string;
  roles: Array<'Admin' | 'GestorComercial' | 'Comercial' | 'Leitura'>;
  updatedAt?: string | null;
}
