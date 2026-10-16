/* eslint-disable */

export interface AuthUserDto {

  /**
   * Capabilities the session's roles grant, mapped to the ownership scope of each. Keys are Capability values. Sent ready so the client never reimplements the permission matrix. This is a reflection, not authorization — the backend rejects the call regardless.
   */
  capabilities?: {
[key: string]: 'mine' | 'team' | 'all';
};
  email?: string;
  id?: string;
  isActive?: boolean;
  name?: string;
  roles?: Array<'Admin' | 'GestorComercial' | 'Comercial' | 'Leitura'>;
}
