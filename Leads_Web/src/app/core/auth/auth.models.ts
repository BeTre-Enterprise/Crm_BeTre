export const AUTH_ROLES = ['Admin', 'GestorComercial', 'Comercial', 'Leitura'] as const;

export type AuthRole = (typeof AUTH_ROLES)[number];

export type AuthStatus = 'anonymous' | 'authenticated' | 'loading';
