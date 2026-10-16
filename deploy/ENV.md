# Variáveis do CRM BeTre (VPS)

Arquivo na raiz: `.env.hml` (gitignored). `chmod 600` na VPS.

Mesmo padrão de nomes do JiuWay/AtendTre. O `docker-compose.yml` mapeia para as chaves internas da API.

## Públicas / CORS

| Chave | Exemplo HML |
|-------|-------------|
| `APP_WEB_BASE_URL` | `https://crm-hml.betre.com.br` |
| `API_PUBLIC_URL` | `https://api-crm-hml.betre.com.br` (build do Angular → `apiBaseUrl`) |
| `ALLOWED_ORIGINS_0` | `https://crm-hml.betre.com.br` |
| `OFFICIAL_SITE_URL` | `https://www.betre.com.br` (front) |
| `CAPTCHA_SITE_KEY` | Site Key Turnstile (**pública**, vai no build Angular) |
| `CAPTCHA_TEST_TOKEN` | Só helper `/public/lead-test` (Dev); vazio em HML/prod |
| `CONSENT_VERSION` | Versão do consentimento LGPD no front (ex.: `betre-site-hml`) |

## Compose

| Chave | Exemplo |
|-------|---------|
| `IMAGE_TAG` | `hml` |
| `NG_CONFIGURATION` | `hml` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `RESTART_POLICY` | `unless-stopped` |

Portas HML ficam no `docker-compose.yml` (default `5085` / `3085`), como no JiuWay. Em prod, `.env.prod` sobrescreve com `5086` / `3086`. `AllowedHosts` = `*` (igual AtendTre/JiuWay).

## Postgres (nativo)

| Chave | Exemplo |
|-------|---------|
| `POSTGRES_DB` | `crm_betre_hml` |
| `POSTGRES_USER` | `crm_betre_hml` |
| `POSTGRES_PASSWORD` | secret |

Compose monta: `Host=host.docker.internal;…Database=${POSTGRES_DB};…`

## JWT / seed

| Chave | Exemplo |
|-------|---------|
| `AUTH_JWT_ISSUER` | `betre-crm-hml` |
| `AUTH_JWT_AUDIENCE` | `betre-crm-web` |
| `AUTH_JWT_SIGNINGKEY` | ≥ 32 chars |
| `AUTH_JWT_ACCESS_TOKEN_MINUTES` | `15` |
| `AUTH_JWT_REFRESH_EXPIRES_DAYS` | `7` |
| `SEED_SUPERADMIN_EMAIL` | `Admin@betre.com.br` |
| `SEED_SUPERADMIN_PASSWORD` | secret |
| `SEED_SUPERADMIN_FULLNAME` | `BeTre Admin` |

## E-mail

| Chave | Exemplo |
|-------|---------|
| `EmailSettings__Enabled` | `true` |
| `EmailSettings__Host` | `smtp.titan.email` |
| `EmailSettings__Port` | `465` |
| `EmailSettings__Username` / `__Password` | Titan |
| `EmailSettings__EnableSsl` | `true` |
| `EmailSettings__FromEmail` / `__FromName` | no-reply |
| `EmailSettings__ToList` | inbox de leads |

## Outros

```env
CAPTCHA_BYPASS=false
CAPTCHA_SECRET=...          # secret da API (nunca no front)
CAPTCHA_SITE_KEY=...        # site key do front (build arg)
COMMUNICATION_AUTOMATION_ENABLED=false
SERILOG_MINIMUM_LEVEL=Information
OTEL_EXPORTER_OTLP_ENDPOINT=
BETRE_PDF_BROWSER_PATH=/usr/bin/chromium
```

O Web regenera `src/environments/environment*.ts` no build (`tools/inject-web-env.mjs` / `npm run env:inject`).

CRM **não** usa MinIO / face (ignorado neste projeto).

## Nginx

**Não há conf Nginx neste repositório.** Na VPS:

- `crm-hml` → `127.0.0.1:3085`
- `api-crm-hml` → `127.0.0.1:5085`

## Migration

Só `CRM000_InitialPostgres`. Ver `Leads_API/docs/deploy/release-runbook.md`.
