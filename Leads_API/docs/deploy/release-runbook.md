# Runbook de release — CRM BeTre (Postgres)

> **Este documento não autoriza deploy.** Descreve como fazer quando alguém com autoridade decidir.

## Estado do schema (código atual)

| Item | Valor |
|------|--------|
| Provider | **PostgreSQL** (`UseNpgsql`) |
| Migration no repo | **1** — `20261016063712_CRM000_InitialPostgres` |
| Runbook antigo CRM033→CRM074 (34 migrations SQL Server) | **Obsoleto** — não aplicar nesta árvore |

Se a VPS antiga ainda tiver SQL Server / base CRM033, isso é um **projeto de migração de dados separado**. Greenfield HML usa só `CRM000`.

## 1. O que entra na release HML greenfield

1. Schema inicial via `CRM000`.
2. Binários API + Web (Compose).
3. Seed admin opcional (`SEED_ADMIN_*`) se a base estiver vazia.

## 2. Backup

Antes de qualquer alteração em ambiente com dados:

- Dump Postgres (`pg_dump -Fc`).
- Volume Docker `crm_attachments` (anexos).
- Cópia do `.env.hml` / `.env.prod` (fora do git).

Verificar backup restaurando em cópia isolada.

## 3. Sequência HML (padrão BeTre)

1. Provisionar DB/user + `pg_hba`.
2. Preencher `.env.hml` (`deploy/ENV.md`).
3. `dotnet ef database update` (ou SQL gerado) **antes** ou com janela controlada — **não** há `Migrate` automático no boot.
4. `./deploy/deploy-vps.sh hml`
5. Nginx + Certbot no host.
6. Smoke (§4).

Ordem: **API saudável antes da Web** (compose já espera health da API).

## 4. Smoke

```bash
curl -fsS http://127.0.0.1:5085/health/live
curl -fsS http://127.0.0.1:5085/health/ready
curl -I https://crm-hml.betre.com.br/login
```

E2E `@critical` **somente em HML**:

```bash
E2E_BASE_URL=https://crm-hml.betre.com.br \
E2E_API_URL=https://api-crm-hml.betre.com.br \
E2E_EMAIL=... E2E_PASSWORD=... \
E2E_REQUIRED=true E2E_SKIP_WEB_SERVER=true npm run e2e:critical
```

Não rodar `@critical` em produção (cria lixo comercial).

## 5. Abortar

- Migration falha → não seguir; restaurar dump.
- `/health/ready` falha → não publicar DNS/Nginx.
- Login ou captura de lead (Turnstile) falha → investigar antes de prod.

## 6. Depois do HML

- [ ] `COMMUNICATION_AUTOMATION_ENABLED=false`
- [ ] Logs sem exceção recorrente
- [ ] PDF de proposta (Chromium na imagem API)
- [ ] Só então espelhar secrets/portas/DNS de **prod** (script ainda bloqueia prod de propósito)

## 7. Proibições

- Não resetar/apagar banco de produção.
- Não aplicar as 34 migrations do runbook SQL Server antigo.
- Não expor portas da API/Web fora de `127.0.0.1`.
- Não commitar `.env.hml` / senhas.
