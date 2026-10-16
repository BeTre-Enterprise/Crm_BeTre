import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, of, shareReplay } from 'rxjs';

import type { UserDto } from '@core/api/generated';
import { ApiApiService } from '@core/api/generated/services/api-api.service';
import { AuthService } from '@core/auth/auth.service';

export interface OwnerOption {
  readonly id: string;
  readonly label: string;
  readonly email: string;
  readonly roles: readonly string[];
}

@Injectable({ providedIn: 'root' })
export class UsersLookupService {
  private readonly api = inject(ApiApiService);
  private readonly auth = inject(AuthService);
  private readonly activeUsers$ = this.loadUsers().pipe(
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  getOwnerOptions(): Observable<readonly OwnerOption[]> {
    return this.activeUsers$;
  }

  formatOwnerLabel(ownerId: string | null | undefined): Observable<string> {
    if (!ownerId) {
      return of('Sem responsável');
    }

    return this.getOwnerOptions().pipe(
      map((users) => users.find((user) => user.id === ownerId)?.label ?? ownerId),
    );
  }

  private loadUsers(): Observable<readonly OwnerOption[]> {
    const currentUser = this.auth.user();

    if (!this.auth.can('users.read')) {
      return of(currentUser ? [toOwnerOption(currentUser)] : []);
    }

    return this.api
      .searchUsers({
        page: 1,
        pageSize: 200,
        isActive: true,
        sortBy: 'name',
        sortDir: 'asc',
      })
      .pipe(
        map((response) => (response.items ?? []).filter(hasId).map(toOwnerOption)),
        catchError(() => of(currentUser ? [toOwnerOption(currentUser)] : [])),
      );
  }
}

function hasId(user: UserDto): user is UserDto & { id: string } {
  return !!user.id;
}

function toOwnerOption(user: {
  id?: string;
  name?: string;
  email?: string;
  roles?: readonly string[];
}): OwnerOption {
  const name = user.name?.trim();
  const email = user.email?.trim();
  const label = name && email ? `${name} (${email})` : name || email || user.id || 'Usuário';

  return {
    id: user.id ?? '',
    label,
    email: email ?? '',
    roles: user.roles ?? [],
  };
}
