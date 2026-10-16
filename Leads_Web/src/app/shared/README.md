# Shared

Reusable presentational components, pipes, directives and small UI utilities live here.

Shared code should not own business workflows.

## FE-006 base

- `ui/page-header`: page title, context and actions.
- `ui/data-table-shell`: listing shell with loading, empty, error and pagination states.
- `ui/filter-bar`: reusable filter/action container.
- `ui/states`: empty/loading/error states.
- `ui/status-badge`: compact status display.
- `ui/value`: money and date/time value components.
- `ui/dialogs`: confirmation dialog.
- `ui/form-error-summary`: form validation summary.
- `pipes`: money, date/time and status label formatting.
- `directives`: permission helpers for template visibility.

See `docs/design-system.md` for usage conventions.
