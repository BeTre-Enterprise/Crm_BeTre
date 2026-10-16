# HTTP error handling

FE-004 centralizes HTTP error handling for the CRM frontend.

## Interceptors

Configured in `src/app/app.config.ts`:

- `apiHeadersInterceptor`: sends common API headers.
- `authInterceptor`: attaches `Authorization: Bearer <token>` when a session token exists.
- `errorInterceptor`: normalizes API errors and triggers consistent UX behavior.

The auth interceptor does not attach bearer tokens to `/auth/login`.

## API error shape

The frontend maps the backend `ApiError` shape:

```ts
{
  status?: number;
  message?: string;
  code?: string | null;
  propertyName?: string | null;
  requestId?: string | null;
  traceId?: string | null;
  errors?: Array<{ field?: string; error?: string }> | null;
}
```

`normalizeApiError` converts this shape to a stable `NormalizedApiError` for UI code.

## Status behavior

- `400`: validation errors are left for forms when field errors exist; otherwise a warning toast is shown.
- `401`: protected requests clear the session and redirect to `/login?reason=expired`.
- `403`: redirects to `/forbidden` and shows an access denied toast.
- `404`: shows not-found feedback; unknown app routes render `/not-found`.
- `409` with `code = concurrency_conflict`: publishes to `ConcurrencyConflictService`, and `ConcurrencyConflictPrompt` asks the user to reload or keep editing. See [`api-boundary.md`](api-boundary.md).
- `409` (other codes): shows conflict feedback for incompatible state (`lead already converted`, `proposal not in draft`).
- `422`: with field errors, left for the form; otherwise shows an "operation not allowed now" toast.
- `415`: shows contract/media type feedback.
- `429`: shows rate-limit feedback.
- `500`: shows a generic internal error toast.

## Toasts

`ToastService` is the global feedback channel. The viewport lives in the root component so it works on login, shell and error pages.

Use toasts for operational feedback that should not block the workflow. Avoid replacing form-level validation with toasts.

## Form errors

Use `FormErrorMapper` in form components:

```ts
const message = formErrorMapper.applyApiError(form, error);
```

- Returns `null` when API field errors were applied to controls.
- Returns a general message when there are no field-specific errors.
- Field errors are stored under the `api` validation key.

## Loading state

For now, loading is component-owned with local signals such as `isSubmitting` or `isLoading`. Shared request state can be introduced later when repeated list/detail modules create real duplication.
