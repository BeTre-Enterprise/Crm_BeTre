import type { Capability } from '@core/api/generated';
import type { AuthRole } from '@core/auth/auth.models';
import type { CapabilityScope } from '@core/auth/capabilities';

export const USER_ROLES = [
  'Admin',
  'GestorComercial',
  'Comercial',
  'Leitura',
] as const satisfies readonly AuthRole[];

export interface PagedResult<T> {
  items?: readonly T[];
  total?: number;
  page?: number;
  pageSize?: number;
}

export interface UserFilters {
  page?: number;
  pageSize?: number;
  query?: string | null;
  isActive?: boolean | null;
  role?: string | null;
  sortBy?: string | null;
  sortDir?: string | null;
}

export interface UserDto {
  id: string;
  name: string;
  email: string;
  roles: readonly AuthRole[];
  isActive: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

/**
 * Convite de acesso.
 *
 * Não há senha aqui de propósito: quem define a senha é o titular, por um link de uso
 * único que expira. Senha escolhida por administrador chega ao usuário por algum canal —
 * e-mail, mensagem, papel — e fica lá, legível, para sempre.
 */
export interface UserCreateRequest {
  name: string;
  email: string;
  roles: readonly AuthRole[];
}

export interface UserUpdateRequest {
  name: string;
  email: string;
  roles: readonly AuthRole[];
}

/**
 * Resultado de um convite ou de uma redefinição iniciada por administrador.
 *
 * O link não vem na resposta de propósito: ele pertence a quem recebe, por e-mail.
 * Administrador que enxerga o link entra na conta.
 */
export interface AccessInvite {
  userId: string;
  email: string;
  expiresAt: string;
  revokedSessions: number;
}

/** Papéis do usuário mais as capabilities que eles concedem, com o escopo de cada uma. */
export interface UserAccess {
  user: UserDto;
  capabilities: Readonly<Partial<Record<Capability, CapabilityScope>>>;
}

/**
 * Um evento do ciclo de vida do acesso, já traduzido para leitura.
 *
 * Vem da auditoria, mas não é a auditoria: `AuditLog` guarda before/after, IP, request id
 * e trace — material técnico e de compliance. Aqui só interessa o que mudou no acesso,
 * quem mudou e quando. Misturar os dois transforma uma tela de administração em um dump.
 */
export interface UserAccessEvent {
  id: string;
  occurredAt: string;
  actorEmail: string | null;
  summary: string;
  tone: 'info' | 'success' | 'warning' | 'danger';
}

export function roleLabel(role: string): string {
  const labels: Record<string, string> = {
    Admin: 'Admin',
    GestorComercial: 'Gestor comercial',
    Comercial: 'Comercial',
    Leitura: 'Leitura',
  };
  return labels[role] ?? role;
}
