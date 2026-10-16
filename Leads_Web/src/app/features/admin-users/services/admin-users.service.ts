import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

import type { SearchUsers$Params, UserDto as ApiUserDto } from '@core/api/generated';
import { ApiApiService } from '@core/api/generated/services/api-api.service';
import { UsersApiService } from '@core/api/generated/services/users-api.service';
import { AuditLogsService } from '@features/audit/services/audit-logs.service';

import type {
  AccessInvite,
  PagedResult,
  UserAccess,
  UserAccessEvent,
  UserCreateRequest,
  UserDto,
  UserFilters,
  UserUpdateRequest,
} from '../models/admin-users.models';
import { toAccessEvents } from '../models/user-access-history';

@Injectable({ providedIn: 'root' })
export class AdminUsersService {
  private readonly api = inject(ApiApiService);
  private readonly usersApi = inject(UsersApiService);
  private readonly audit = inject(AuditLogsService);

  search(filters: UserFilters): Observable<PagedResult<UserDto>> {
    const params: SearchUsers$Params = {
      ...filters,
      role: filters.role as SearchUsers$Params['role'],
      sortBy: filters.sortBy as SearchUsers$Params['sortBy'],
      sortDir: filters.sortDir as SearchUsers$Params['sortDir'],
    };
    return this.api.searchUsers(params).pipe(
      map((response) => ({
        ...response,
        items: response.items?.map(mapUser),
      })),
    );
  }

  getById(id: string): Observable<UserDto> {
    return this.api.getUserById({ id }).pipe(map(mapUser));
  }

  create(body: UserCreateRequest): Observable<UserDto> {
    return this.api.createUser({ body: { ...body, roles: [...body.roles] } }).pipe(map(mapUser));
  }

  update(id: string, body: UserUpdateRequest): Observable<UserDto> {
    return this.api
      .updateUser({ id, body: { ...body, roles: [...body.roles] } })
      .pipe(map(mapUser));
  }

  activate(id: string): Observable<UserDto> {
    return this.api.activateUser({ id }).pipe(map(mapUser));
  }

  deactivate(id: string): Observable<UserDto> {
    return this.api.deactivateUser({ id }).pipe(map(mapUser));
  }

  delete(id: string): Observable<void> {
    return this.api.deleteUser({ id });
  }

  /** Papéis do usuário mais as capabilities efetivas, direto da matriz do backend. */
  getAccess(id: string): Observable<UserAccess> {
    return this.usersApi.getUserAccess({ id }).pipe(
      map((access) => ({
        user: mapUser(access.user),
        capabilities: access.capabilities as UserAccess['capabilities'],
      })),
    );
  }

  /**
   * Histórico de acesso da conta, já traduzido para leitura.
   *
   * Sai da auditoria porque é lá que o backend registra a mudança — mas o que chega à tela
   * são frases sobre acesso, não o registro técnico com before/after, IP e trace.
   */
  getAccessHistory(id: string): Observable<readonly UserAccessEvent[]> {
    return this.audit
      .search({ entityType: 'User', entityId: id, page: 1, pageSize: 50, sortDir: 'desc' })
      .pipe(map((page) => toAccessEvents(page.items ?? [])));
  }

  /**
   * Dispara a redefinição de senha: o backend revoga as sessões e envia um link de uso
   * único. Nenhuma senha trafega — quem redefine é o dono da conta.
   */
  resetPassword(id: string): Observable<AccessInvite> {
    return this.api.resetUserPassword({ id });
  }
}

function mapUser(user: ApiUserDto): UserDto {
  return {
    id: user.id,
    name: user.name,
    email: user.email,
    roles: user.roles,
    isActive: user.isActive,
    createdAt: user.createdAt,
    updatedAt: user.updatedAt,
  };
}
