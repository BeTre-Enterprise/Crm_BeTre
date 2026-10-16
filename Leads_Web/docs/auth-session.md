# Auth, session and guards

FE-003 adds the first real authentication foundation for the CRM frontend.

## API endpoints

The auth flow uses the HTTP client:

- `POST /api/v1/auth/login`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/logout`
- `GET /api/v1/auth/me`
- `GET /api/v1/auth/admin-check` remains available for future admin-specific checks.

Manual code must stay outside `src/app/core/api/generated`.

## Session model

- `AuthService` owns the current token, current user and auth status.
- The JWT access token is stored in `localStorage` under `betre.crm.accessToken`.
- Token storage is encapsulated by `TokenStorageService` so it can be replaced later without touching components.
- App bootstrap calls `GET /api/v1/auth/me` when a saved token exists.
- If `me` fails, `AuthService` attempts `POST /api/v1/auth/refresh` using the HttpOnly refresh-token cookie.
- Logout calls `POST /api/v1/auth/logout`, then clears local token and user state.

## Roles

The API roles currently used by the frontend are:

- `Admin`: full administrative access.
- `GestorComercial`: commercial management access without user/LGPD administration.
- `Comercial`: commercial write access.
- `Leitura`: read-only operational access.

Roles are **identity**, not permission. What the interface may offer comes from the
capability map the backend sends in `/auth/login` and `/auth/me` — capability name to
ownership scope (`mine` / `team` / `all`).

Deriving that map here would mean reimplementing the backend permission matrix on the
client, and the copy that drifts is the one that lies: an interface that promises what the
backend denies, or hides what it allows.

Helpers live in `src/app/core/auth/capabilities.ts`, and `AuthService` exposes them for
templates and feature components:

- `can(capability)` — the session may perform the action, in any scope.
- `canAll(capabilities)` / `canAny(capabilities)`
- `scopeOf(capability)` — `'mine' | 'team' | 'all'`, or `null` when not granted.

`hasRole(user, role)` and `hasAnyRole(user, roles)` remain in
`src/app/core/auth/auth.permissions.ts` for the few places where the question really is
about identity — onboarding content addressed to a profile, showing the role on the
profile page. `npm run capabilities:check` fails when a permission decision asks for a
role instead.

None of this is authorization. It is reflection: it exists so the interface does not offer
an action that will fail. The backend refuses the call either way.

## Guards

- `authGuard` redirects anonymous users to `/login?returnUrl=...`.
- `capabilityGuard` reads `route.data.capabilities` and requires **all** of them,
  redirecting to `/forbidden`. An anonymous visitor goes to `/login?returnUrl=...`
  instead: `/forbidden` says "you may not", which is the wrong answer for someone who
  simply has not signed in.

Example route metadata:

```ts
{
  path: 'users',
  canActivate: [authGuard, capabilityGuard],
  data: { capabilities: ['users.read'] as Capability[] }
}
```

The menu declares the same capabilities as the route it points to, and
`navigation-routes.spec.ts` compares the two lists. They were once kept by hand and
diverged: `/app/audit-logs` let `Leitura` in, and `Leitura` has no `audit.read` — the page
opened and every call came back 403.

## Interceptors

- `bearerTokenInterceptor` attaches `Authorization: Bearer <token>` when a token exists.
- `authErrorInterceptor` tries one refresh on protected-request `401`; if refresh fails, it clears the session and redirects to login.
- Login `401` is left for the login page to show credential feedback.
