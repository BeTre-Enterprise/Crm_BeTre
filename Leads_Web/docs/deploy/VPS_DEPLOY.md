# Deploy VPS — CRM BeTre (padrão atual)

Atualizado para o padrão BeTre usado em JiuWay/AtendTre/Cidadão.

## Topologia alvo (HML primeiro)

| Item | Valor |
|------|--------|
| Código na VPS | `/srv/betre/sistemas/crm_betre` |
| Compose project | `crm-betre-hml` |
| Web (localhost) | `127.0.0.1:3085` |
| API (localhost) | `127.0.0.1:5085` |
| DNS Web HML | `crm-hml.betre.com.br` → `168.231.93.218` |
| DNS API HML | `api-crm-hml.betre.com.br` → `168.231.93.218` |
| DNS Web prod | `crm.betre.com.br` → `168.231.93.218` |
| DNS API prod | `api-crm.betre.com.br` → `168.231.93.218` |
| Postgres | nativo no host (`crm_betre_hml` / prod separado) |
| TLS / proxy / CSP / HSTS | **Só no Nginx do host** (criado na VPS na hora do deploy). Não há conf Nginx neste repo. |

Landing `www.betre.com.br` / `betre.com.br` não faz parte deste compose — não alterar sem validação.
API do CRM é `api-crm*.betre.com.br` (não `api.betre.com.br`).

## Artefatos no repo

- `docker-compose.yml` (raiz `crm_betre`)
- `deploy/deploy-vps.sh`
- `deploy/ENV.md` — lista de variáveis
- `.env.hml` — nomes no padrão JiuWay (`APP_WEB_BASE_URL`, `POSTGRES_*`, `AUTH_JWT_*`, `EmailSettings__*`), **gitignored**, `chmod 600`
- `Leads_API/src/BeTre.Leads.Web/Dockerfile` — runtime (+ Chromium p/ PDF), igual AtendTre
- `Leads_Web/Dockerfile` — build Angular `hml` + Nginx alpine mínimo (só SPA; TLS/CSP = host)

## Antes do primeiro up

1. Criar role/DB Postgres HML + `pg_hba` para `172.16.0.0/12` (padrão BeTre VPS).
2. Preencher `.env.hml` (sem `TROCAR_*`).
3. Aplicar migration **`CRM000_InitialPostgres`** (única no código atual).
4. DNS HML apontando para a VPS.
5. Nginx host: proxy Web→3085, API→5085 + headers (CSP/HSTS).

## Subida

```bash
cd /srv/betre/sistemas/crm_betre
chmod 600 .env.hml
chmod +x deploy/deploy-vps.sh
./deploy/deploy-vps.sh hml
```

## Smoke

```bash
curl -fsS http://127.0.0.1:5085/health/live
curl -fsS http://127.0.0.1:5085/health/ready
curl -I https://crm-hml.betre.com.br/login
curl -fsS https://api-crm-hml.betre.com.br/health/ready
docker ps --filter name=crm-betre-hml --format 'table {{.Names}}\t{{.Status}}'
```

## Segurança operacional

- `COMMUNICATION_AUTOMATION_ENABLED=false` no go-live.
- Auto-reply de lead usa SMTP real assim que estiver configurado — em HML prefira inbox de teste.
- Não expor 3085/5085 na internet (só UFW 22/80/443).
- Prod: script bloqueia até liberar; secrets distintos do HML.

## Legado (referência histórica)

Publicações antigas usavam `/var/www/leadsweb`, systemd `betre-leads-api` e SQL Server `.bak`. O código atual é **PostgreSQL** + containers. Não misturar runbooks.
