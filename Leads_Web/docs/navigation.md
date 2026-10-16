# App shell and navigation

FE-005 introduces the authenticated CRM shell under `/app`.

## Route model

- Public routes stay outside the shell:
  - `/login`
  - `/forbidden`
  - `/not-found`
- Authenticated routes use `AppLayout` under `/app`.
- `/app` redirects to `/app/dashboard`.
- Feature routes are lazy-loaded under their bounded feature modules.

## Layout structure

```text
src/app/layouts/app-layout
src/app/core/navigation
src/app/shared/ui/sidebar
src/app/shared/ui/header
src/app/shared/ui/breadcrumbs
```

`AppLayout` owns only the shell composition:

- sidebar
- header
- breadcrumbs
- main router outlet

Feature-specific logic should not be placed in the layout.

## Navigation groups

The main menu is declared in `src/app/core/navigation/main-navigation.ts`.

Groups:

- Operação
- Pricing / Comercial
- Administração
- Compliance

Each menu item declares:

- `label`
- `route`
- `icon`
- `group`
- `roles`

Use real API roles:

Each item declares the capabilities the session needs, not a list of roles: `/app/users`
asks for `users.read`, `/app/audit-logs` for `audit.read`, `/app/lgpd` for `lgpd.read`.

The declared list must match the guard on the route it points to —
`navigation-routes.spec.ts` compares the two. They were once kept by hand and diverged:
`/app/audit-logs` was offered to `Leitura`, which has no `audit.read`, so the page opened
and every call came back 403.

## Adding a new feature

1. Add or update the feature route under `/app`.
2. Add a navigation item in `main-navigation.ts`.
3. Set `data.breadcrumb` for breadcrumbs.
4. Declare `data.capabilities` on the route and the same list on the navigation item.
5. Keep feature loading lazy.

## Header

The header shows:

- current authenticated user
- roles
- profile menu
- notifications

The profile menu centralizes profile, settings, privacy and logout entry points. Notifications have a dedicated list route; automation coverage still evolves with the notification module.
