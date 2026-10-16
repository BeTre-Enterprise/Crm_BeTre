import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router } from '@angular/router';

import type { Capability } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';

/**
 * Libera a rota quando a sessão tem **todas** as capabilities declaradas em
 * `data.capabilities`.
 *
 * Substitui o guard por papel. A rota por papel repetia a matriz de permissões numa
 * segunda lista, mantida à mão, e as duas divergiram: `/app/audit-logs` liberava `Leitura`,
 * que não tem `audit.read` — a tela abria e toda chamada voltava 403.
 *
 * **Não é autorização.** Cada endpoint decide sozinho; o guard existe para não levar
 * alguém a uma tela que só sabe mostrar erro.
 */
export const capabilityGuard: CanActivateFn = (route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isAuthenticated()) {
    return router.createUrlTree(['/login'], {
      queryParams: {
        returnUrl: state.url,
      },
    });
  }

  const required = requiredCapabilities(route);

  // Uma rota sem `capabilities` é só autenticada — declarar a lista vazia continua
  // significando "qualquer sessão", como no guard anterior.
  if (required.length === 0 || auth.canAll(required)) {
    return true;
  }

  return router.createUrlTree(['/forbidden']);
};

function requiredCapabilities(route: ActivatedRouteSnapshot): Capability[] {
  const declared = route.data['capabilities'];
  return Array.isArray(declared) ? (declared as Capability[]) : [];
}
