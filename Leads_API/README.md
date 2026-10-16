# Crm_BeTre API

## Estado atual da plataforma

A API sustenta a captura publica de leads e o CRM autenticado da BeTre em `https://crm.betre.com.br`, com modulos de leads, empresas, contatos, oportunidades, atividades, estimativas, propostas, administracao, auditoria e LGPD.

Principais capacidades da rodada de junho de 2026:

- ordenacao unica e reordenacao administrativa das etapas do funil;
- secoes adicionais configuraveis em propostas, persistidas e incluidas no HTML/PDF, agora com conteudo rico simples para textos, listas e tabelas;
- fechamento de propostas integrado ao status da oportunidade;
- envio de proposta e criacao de usuario estabilizados com dependencia explicita de `MimeKit`;
- solicitacao autenticada de alteracao de e-mail da conta, encaminhada por SMTP para atendimento BeTre e auditada;
- autenticacao JWT com refresh token e RBAC (`Admin`, `GestorComercial`, `Comercial`, `Leitura`);
- health checks em `/health/live` e `/health/ready`.

Esta rodada depende da migration `20260611123247_CRM030_StageOrderingAndProposalSections`. Em producao, gere e revise o SQL idempotente, faca backup do banco e aplique a migration antes de publicar o novo binario.

Validacao recomendada:

```powershell
dotnet restore LeadsApi.sln
dotnet build LeadsApi.sln -c Release
dotnet test LeadsApi.sln -c Release --no-build
dotnet ef migrations list `
  --project src/BeTre.Leads.Infrastructure `
  --startup-project src/BeTre.Leads.Web
```

API em **.NET 8** (Clean Architecture) para captura de leads via formulário/landing page, persistindo em **PostgreSQL** e disparando notificações por **e-mail** com proteção anti-spam (**Captcha + Rate Limiting + CORS**).

---

## 1) Visão geral



A **Crm_BeTre API** recebe dados do formulário do site, valida a submissão (incluindo **Cloudflare Turnstile**), salva o lead no banco e tenta enviar e-mails (**notificação interna + auto-reply** para o usuário).

## Arquitetura e ADRs

As decisões de arquitetura que orientam a evolução do CRM ficam em `docs/architecture/`.
O índice, o grafo de dependências entre camadas e o fluxo de uma requisição estão em
[`docs/architecture/README.md`](docs/architecture/README.md).

As regras de dependência da ADR-0001 são verificadas por
`tests/BeTre.Leads.Tests/Architecture/LayerDependencyTests.cs`.

## Dados: inventário e compatibilidade

- [`docs/data/schema-inventory.md`](docs/data/schema-inventory.md) — inventário do schema
  atual (tabelas, colunas, índices, FKs e query filters), derivado do
  `LeadsDbContextModelSnapshot`.
- [`docs/data/compatibility-map.md`](docs/data/compatibility-map.md) — mapa
  `origem → destino/backfill` das mudanças estruturais previstas, com critérios de
  reconciliação.

- [`docs/data/migration-playbook.md`](docs/data/migration-playbook.md) — playbook
  expand/backfill/validate/contract, guardrails automáticos e harness de teste de
  migration com dados legados.
- [`docs/data/evolution-guardrails.md`](docs/data/evolution-guardrails.md) — guardrails de
  backup, restauração de ensaio, dry-run, reconciliação e critérios de abortar.

A paridade entre o inventário e o modelo real é verificada por
`tests/BeTre.Leads.Tests/Architecture/SchemaInventoryTests.cs`. Os guardrails de migration
ficam em `tests/BeTre.Leads.Tests/Migrations/`.

## Deploy

Padrão BeTre atual (Compose + `/srv/betre` + Postgres nativo + Nginx no host):

- Compose / script: `../docker-compose.yml`, `../deploy/deploy-vps.sh`, `../deploy/ENV.md`
- Guia Web/VPS: [`../Leads_Web/docs/deploy/VPS_DEPLOY.md`](../Leads_Web/docs/deploy/VPS_DEPLOY.md)
- Runbook de schema (Postgres `CRM000`, não o antigo SQL Server): [`docs/deploy/release-runbook.md`](docs/deploy/release-runbook.md)

Índice da documentação: [`docs/README.md`](docs/README.md).

### Fluxo do lead (alto nível)



```mermaid

flowchart LR
  A["Frontend / Landing Page"] -->|"POST /api/v1/leads"| B["Crm_BeTre API"]

  B -->|"FluentValidation"| C{"Validação OK?"}
  C -->|"não"| E["400 Validation failed"]
  C -->|"sim"| D["Turnstile (Captcha)"]

  D -->|"inválido"| F["401 Captcha validation failed"]

  D -->|"válido"| H["Persistência (EF Core)"]
  H --> G[("PostgreSQL")]

  H --> I["Envio de e-mails (MailKit + Polly)"]
  I --> J["201 Created + X-Request-Id"]

```

### Comportamentos importantes



- **X-Request-Id**: se o cliente enviar, a API reutiliza; senão gera e devolve no response header. Logs usam scope `XRequestId`.

- Em **DEV**, `GET /` redireciona para o Swagger.

- Em **PROD**, `GET /` retorna status JSON e o Swagger **não é publicado**.



---



## 2) Tecnologias / stack

- .NET 8 (ASP.NET Core)
- Clean Architecture (Web / Application / Domain / Infrastructure / Tests)
- EF Core + PostgreSQL
  - migrations em: `src/BeTre.Leads.Infrastructure/Persistence/Migrations`
- Serilog (console + file rolling em `logs/`)
- FluentValidation
- Cloudflare Turnstile (captcha)
- MailKit + Polly (retry: **2s, 4s, 8s**)
- Rate Limiting (policy `leads-post`: **10 req/min por IP**)
- CORS via `CORS_ALLOWED_ORIGINS` (CSV)

---

## 3) Requisitos para rodar local

- .NET SDK 8
- PostgreSQL 16+
  - banco dedicado: `crm_betre`
- Node: **não é necessário** (apenas para o front)
- (Opcional) Postman / Insomnia para testar requisições

---

## 4) Setup local passo a passo

### 4.0) Estrutura do repositório (resumo)


```text

LeadsApi.sln

src/

&nbsp; BeTre.Leads.Web/            # API (Controllers, Swagger, RateLimit, CORS)

&nbsp; BeTre.Leads.Application/     # Use cases + DTOs + Validators

&nbsp; BeTre.Leads.Domain/          # Entidades + Value Objects

&nbsp; BeTre.Leads.Infrastructure/  # EF Core + SMTP + Turnstile + DI

tests/

&nbsp; BeTre.Leads.Tests/           # Unit/Integration tests

```



### 4.1) Clonar e restaurar



```text

git clone <SEU_REPO_GITHUB>

cd LeadsApi

dotnet restore LeadsApi.sln

```



### 4.2) Configurar secrets (preferencial) ou `appsettings.Development.json`



A API já possui `UserSecretsId` configurado no projeto Web. Use **User Secrets** para não commitar credenciais.



> Dica: sempre passe `--project src/BeTre.Leads.Web` para gravar os secrets no projeto correto.



### 4.3) Rodar migrations (EF Core)



Instale a ferramenta (uma vez):



```text

dotnet tool install --global dotnet-ef

```



Aplique migrations no banco:



```text

dotnet ef database update \\

&nbsp; --project src/BeTre.Leads.Infrastructure \\

&nbsp; --startup-project src/BeTre.Leads.Web

```



As migrations ficam em `src/BeTre.Leads.Infrastructure/Persistence/Migrations`.



### 4.4) Rodar a API



```text

dotnet run --project src/BeTre.Leads.Web

```



Por padrão:



- HTTP: `http://localhost:5230`

- HTTPS: `https://localhost:7116`



### 4.5) Testar no Swagger e/ou Postman



- Swagger (DEV): `http://localhost:5230/swagger`

- Endpoint: `POST http://localhost:5230/api/v1/leads`



Exemplo (DEV com bypass ativo):



```text

curl -X POST "http://localhost:5230/api/v1/leads" \\

&nbsp; -H "Content-Type: application/json" \\

&nbsp; -d '{

&nbsp;   "name": "Luis Fernando",

&nbsp;   "email": "luis@example.com",

&nbsp;   "message": "Quero saber mais sobre os serviços.",

&nbsp;   "consentAccepted": true,

&nbsp;   "captchaToken": "aaaaaaaaaa"

&nbsp; }'

```



### 4.6) User Secrets (exemplos prontos)



> Ajuste valores conforme seu ambiente. **Não commitar segredos.**



#### Banco (PostgreSQL)



```text

dotnet user-secrets set "ConnectionStrings:Default" "Host=127.0.0.1;Port=5432;Database=crm_betre;Username=crm_betre;Password=Your_password" \

&nbsp; --project src/BeTre.Leads.Web

```



#### Captcha (Turnstile)



**DEV (bypass habilitado):**



```text

dotnet user-secrets set "CAPTCHA_BYPASS" "true" --project src/BeTre.Leads.Web

dotnet user-secrets set "CAPTCHA_SECRET" "" --project src/BeTre.Leads.Web

```



**PROD (bypass desabilitado):**



```text

dotnet user-secrets set "CAPTCHA_BYPASS" "false" --project src/BeTre.Leads.Web

dotnet user-secrets set "CAPTCHA_SECRET" "TURNSTILE_SECRET_AQUI" --project src/BeTre.Leads.Web

```



> Observação: mesmo que alguém configure `CAPTCHA_BYPASS=true` em produção, o bypass não passa (**só funciona em Development**).



#### SMTP (MailKit)



```text

dotnet user-secrets set "SMTP_HOST" "smtp.seuprovedor.com" --project src/BeTre.Leads.Web

dotnet user-secrets set "SMTP_PORT" "587" --project src/BeTre.Leads.Web

dotnet user-secrets set "SMTP_USERNAME" "no-reply@betre.com.br" --project src/BeTre.Leads.Web

dotnet user-secrets set "SMTP_PASSWORD" "SENHA_AQUI" --project src/BeTre.Leads.Web



dotnet user-secrets set "SMTP_FROM_NAME" "BeTre" --project src/BeTre.Leads.Web

dotnet user-secrets set "SMTP_FROM_EMAIL" "no-reply@betre.com.br" --project src/BeTre.Leads.Web



# Lista de destinatários internos (CSV)

dotnet user-secrets set "SMTP_TO_LIST" "contato@betre.com.br,comercial@betre.com.br" --project src/BeTre.Leads.Web

```



#### CORS (CSV)



```text

dotnet user-secrets set "CORS_ALLOWED_ORIGINS" "http://localhost:3000,https://betre.com.br" \\

&nbsp; --project src/BeTre.Leads.Web

```



---



## 5) Variáveis de ambiente / configuração

Em produção, prefira **variáveis de ambiente** (ou `EnvironmentFile` no systemd).

> Em .NET, `ConnectionStrings:Default` vira `ConnectionStrings__Default`.

| Chave | Descrição | Exemplo | DEV | PROD | Segurança / Observações |
|---|---|---|:--:|:--:|---|
| `ASPNETCORE_ENVIRONMENT` | Ambiente (ex.: Development/Production) | `Production` | ✅ | ✅ | Controla comportamento do Swagger/HTTPS/etc. |
| `ConnectionStrings__Default` (ou `ConnectionStrings:Default`) | String de conexão PostgreSQL | `Host=127.0.0.1;Port=5432;Database=crm_betre;Username=...;Password=...` | ✅ | ✅ | **Não commitar. Obrigatório** para subir. |
| `CORS_ALLOWED_ORIGINS` | Origens permitidas (CSV) | `https://betre.com.br,https://www.betre.com.br` | ◻️ | ✅ | Em PROD, se vazio → bloqueia tudo (**fail-closed**). |
| `CAPTCHA_BYPASS` | Bypass do captcha (apenas DEV) | `true` | ◻️ | ❌ | Mesmo `true` em PROD não funciona. |
| `CAPTCHA_SECRET` | Secret do Turnstile | `0x0000...` | ◻️ | ✅ | Obrigatório quando `CAPTCHA_BYPASS=false`. **Não commitar.** |
| `SMTP_HOST` | Host SMTP | `smtp.seuprovedor.com` | ◻️ | ✅* | **Não commitar.** Necessário p/ envio. |
| `SMTP_PORT` | Porta SMTP | `587` | ◻️ | ✅* | Normalmente 587 (STARTTLS) ou 465 (SSL/TLS). |
| `SMTP_SECURITY` | Segurança SMTP | `starttls` | ◻️ | ◻️ | Aceita `ssl`, `starttls` ou `auto`; porta 465 assume `ssl`. |
| `SMTP_USERNAME` | Usuário SMTP | `no-reply@betre.com.br` | ◻️ | ✅* | **Não commitar.** |
| `SMTP_PASSWORD` | Senha SMTP | `******` | ◻️ | ✅* | **Não commitar.** |
| `SMTP_FROM_NAME` | Nome do remetente | `BeTre` | ◻️ | ✅* | - |
| `SMTP_FROM_EMAIL` | E-mail do remetente | `no-reply@betre.com.br` | ◻️ | ✅* | - |
| `SMTP_TO_LIST` | Destinatários internos (CSV) | `contato@...,comercial@...` | ◻️ | ✅* | Deve ter ao menos 1 destinatário p/ notificação interna. |
| `ACCESS_REQUEST_TO_LIST` | Destinatários das solicitações de acesso (CSV) | `comercial@betre.com.br` | ◻️ | ◻️ | Opcional; usa `SMTP_TO_LIST` e depois o e-mail comercial como fallback. |
| `EMAIL_CHANGE_REQUEST_TO_LIST` | Destinatarios das solicitacoes de alteracao de e-mail (CSV) | `suporte@betre.com.br` | ◻️ | ◻️ | Opcional; se ausente usa `SMTP_TO_LIST` e depois o fallback comercial. |
| `EMAIL_PICKUP_DIRECTORY` | Diretório local para e-mails em desenvolvimento | `%TEMP%\betre-crm-emails` | ◻️ | ❌ | Usado apenas em Development quando `SMTP_HOST` não estiver configurado. |
| `LEAD_SENSITIVE_RETENTION_DAYS` | Retencao de IP/UserAgent dos leads, em dias | `90` | ◻️ | ✅ | Se vazio ou invalido, o purge nao executa. |
| `LEAD_SENSITIVE_PURGE_ENABLED` | Habilita/desabilita purge de dados sensiveis | `true` | ◻️ | ◻️ | Defina `false` para pausar o job. Por padrao, roda quando a retencao e valida. |
| `LGPD_RETENTION_LEAD_CLIENT_METADATA_DAYS` | Retencao LGPD de IP/UserAgent de leads, sobrescreve `LEAD_SENSITIVE_RETENTION_DAYS` | `90` | ◻️ | ✅ | Usado pelo job diario de purge de campos estruturados sensiveis. |
| `LGPD_RETENTION_CONTACT_PERSONAL_DAYS` | Politica informativa/configuravel para dados pessoais de contatos | `0` | ◻️ | ✅ | Exposta em `/api/v1/lgpd/retention-policies`; anonimizacao e manual/controlada. |
| `LGPD_RETENTION_ACTIVITY_TEXT_DAYS` | Politica informativa/configuravel para texto livre de atividades | `0` | ◻️ | ✅ | Exposta em `/api/v1/lgpd/retention-policies`; nao ha NLP automatico. |

\* SMTP: a API cria o lead mesmo se SMTP falhar (envio é “best effort” e logado), mas em PROD você provavelmente quer isso configurado.


---



## 6) API Endpoints



### POST `/api/v1/leads`



**URL (local):**



- `POST http://localhost:5230/api/v1/leads`



#### Headers esperados



- `Content-Type: application/json` (**obrigatório**, senão 415)

- `Accept: application/json` (recomendado)

- `X-Request-Id: <string>` (opcional; se não enviar, a API gera e devolve)

- `Origin: <frontend-origin>` (para CORS; enviado pelo browser)



#### Observações



- O campo `consentAccepted` deve ser **flat** (não existe objeto `consent` no payload).

- O campo `captchaToken` deve ter **>= 10 chars**.

- O objeto `client` pode ser omitido: a API sobrescreve com IP/UserAgent detectados no servidor.



#### Payload mínimo (válido)



```json

{

&nbsp; "name": "Fulano de Tal",

&nbsp; "email": "fulano@email.com",

&nbsp; "message": "Olá! Quero um orçamento.",

&nbsp; "consentAccepted": true,

&nbsp; "captchaToken": "aaaaaaaaaa"

}

```



#### Payload completo (exemplo realista)



```json

{

&nbsp; "name": "Fulano de Tal",

&nbsp; "email": "fulano@email.com",

&nbsp; "message": "Tenho interesse em um dashboard para operação.",

&nbsp; "consentAccepted": true,

&nbsp; "consentVersion": "v1.0",

&nbsp; "phone": "+55 41 99999-9999",

&nbsp; "company": "Empresa XYZ",

&nbsp; "subject": "Contato Comercial",

&nbsp; "service": "Data Analytics",

&nbsp; "source": "landing-betre",

&nbsp; "lang": "pt-BR",

&nbsp; "utmSource": "google",

&nbsp; "utmMedium": "cpc",

&nbsp; "utmCampaign": "betre-leads-2026",

&nbsp; "utmTerm": "consultoria dados",

&nbsp; "utmContent": "anuncio-1",

&nbsp; "page": {

&nbsp;   "path": "/servicos/analytics",

&nbsp;   "referrer": "https://google.com/"

&nbsp; },

&nbsp; "captchaToken": "TOKEN_REAL_DO_TURNSTILE_AQUI"

}

```



### Respostas



#### `201 Created`



Header: `X-Request-Id: ...`



```json

{

&nbsp; "id": "6f0f1c91-9f3c-4b54-9c2b-5a4b8fb0c5dd",

&nbsp; "status": "created",

&nbsp; "receivedAt": "2026-02-01T20:15:44.1234567Z"

}

```



#### `400 Validation failed`



```json

{

&nbsp; "status": 400,

&nbsp; "message": "Validation failed",

&nbsp; "errors": [

&nbsp;   { "field": "consentAccepted", "error": "É necessário aceitar os termos de consentimento." },

&nbsp;   { "field": "captchaToken", "error": "Captcha inválido." }

&nbsp; ]

}

```



#### `401 Captcha validation failed`



```json

{

&nbsp; "status": 401,

&nbsp; "message": "Captcha validation failed"

}

```



#### `415 Unsupported media type`



```json

{

&nbsp; "status": 415,

&nbsp; "message": "Unsupported media type. Only application/json is accepted."

}

```



#### `429 Too Many Requests`



Retornado pelo rate limiter (policy `leads-post`: **10 req/min por IP**).



---



## 6.1) Health endpoints



- `GET /health/live` — sempre OK (liveness)

- `GET /health/ready` — pronto quando DB está OK (readiness)



---



## 6.2) Autenticacao JWT e consultas CRM

Endpoints de CRM usam JWT Bearer. Endpoints anonimos: `POST /api/v1/leads`, `POST /api/v1/auth/login`, `GET /health/live` e `GET /health/ready`.

Login:

```text
curl -X POST "http://localhost:5230/api/v1/auth/login" \
  -H "Content-Type: application/json" \
  -d '{ "email": "admin@betre.com.br", "password": "SENHA_FORTE_AQUI" }'
```

Use o `accessToken` retornado:

```text
Authorization: Bearer <accessToken>
```

No Swagger, clique em **Authorize** e informe `Bearer <accessToken>`.

Endpoint protegido:

```text
curl "http://localhost:5230/api/v1/auth/me" \
  -H "Authorization: Bearer <accessToken>"
```

Solicitar alteracao de e-mail da propria conta:

```text
curl -X POST "http://localhost:5230/api/v1/auth/email-change-request" \
  -H "Authorization: Bearer <accessToken>" \
  -H "Content-Type: application/json" \
  -d '{ "requestedEmail": "novo.email@example.com", "reason": "Atualizacao cadastral" }'
```

A solicitacao nao altera o usuario automaticamente; ela envia uma notificacao para atendimento BeTre e registra auditoria para tratamento administrativo.

Leads admin com paginacao, filtro e ordenacao:

```text
curl "http://localhost:5230/api/v1/admin/leads?page=1&pageSize=20&status=Created&sortBy=createdAt&sortDir=desc" \
  -H "Authorization: Bearer <accessToken>"
```

Detalhe de lead admin:

```text
curl "http://localhost:5230/api/v1/admin/leads/<leadId>" \
  -H "Authorization: Bearer <accessToken>"
```

Opportunities com filtro por status/owner:

```text
curl "http://localhost:5230/api/v1/opportunities?page=1&pageSize=20&status=Open&ownerId=<userId>&sortBy=updatedAt&sortDir=desc" \
  -H "Authorization: Bearer <accessToken>"
```

Gestao administrativa de usuarios:

```text
curl "http://localhost:5230/api/v1/users?page=1&pageSize=20&query=ana&isActive=true&role=Comercial" \
  -H "Authorization: Bearer <adminAccessToken>"
```

Criar usuario com senha inicial:

```text
curl -X POST "http://localhost:5230/api/v1/users" \
  -H "Authorization: Bearer <adminAccessToken>" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Ana Comercial",
    "email": "ana.comercial@example.com",
    "password": "SenhaInicial123!",
    "roles": ["Comercial"]
  }'
```

Atualizar dados e papeis:

```text
curl -X PUT "http://localhost:5230/api/v1/users/<userId>" \
  -H "Authorization: Bearer <adminAccessToken>" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Ana Comercial",
    "email": "ana.comercial@example.com",
    "roles": ["Comercial", "Leitura"]
  }'
```

Ativar/desativar e resetar senha:

```text
curl -X POST "http://localhost:5230/api/v1/users/<userId>/deactivate" \
  -H "Authorization: Bearer <adminAccessToken>"

curl -X POST "http://localhost:5230/api/v1/users/<userId>/activate" \
  -H "Authorization: Bearer <adminAccessToken>"

curl -X POST "http://localhost:5230/api/v1/users/<userId>/reset-password" \
  -H "Authorization: Bearer <adminAccessToken>" \
  -H "Content-Type: application/json" \
  -d '{ "password": "NovaSenhaInicial123!" }'
```

Regras do modulo de usuarios:

- Somente `Admin` gerencia usuarios.
- Qualquer usuario autenticado acessa `GET /api/v1/auth/me`.
- `email` e unico.
- Usuario desativado nao autentica.
- O ultimo admin ativo nao pode ser desativado nem perder o papel `Admin`.
- Criacao, atualizacao, ativacao, desativacao e reset de senha geram `AuditLog`.

Guia completo de filtros e ordenacao: `docs/filtering-and-sorting-guide.md`.

---

## 7) Segurança / anti-spam



- CORS **fail-closed** em produção (se `CORS_ALLOWED_ORIGINS` não setar, bloqueia tudo)

- Turnstile (Cloudflare) com bypass **apenas em DEV**

- Rate Limiting: **10 req/min por IP** no `POST /api/v1/leads`

- Kestrel `MaxRequestBodySize`: **100KB**

- Swagger **somente em Development**; em Production não é publicado



---



## 8) Deploy (VPS + Nginx) — objetivo e direto (sem Docker)



### 8.0) PostgreSQL na VPS

Banco novo, do zero. Na VPS (Debian/Ubuntu):

```text
sudo apt update
sudo apt install -y postgresql
sudo -u postgres psql -c "CREATE USER crm_betre WITH PASSWORD 'senha-forte';"
sudo -u postgres psql -c "CREATE DATABASE crm_betre OWNER crm_betre;"
```

A API no mesmo host usa `Host=127.0.0.1`. Depois de publicar, aplique a baseline:

```text
ConnectionStrings__Default='Host=127.0.0.1;Port=5432;Database=crm_betre;Username=crm_betre;Password=senha-forte' \
dotnet ef database update \
  --project src/BeTre.Leads.Infrastructure \
  --startup-project src/BeTre.Leads.Web
```

O seed de administrador só cria o usuário inicial quando o banco ainda não tem usuários.



### 8.1) Publicar (local)



```text

dotnet publish src/BeTre.Leads.Web/BeTre.Leads.Web.csproj -c Release -o ./publish

```



Envie a pasta `./publish` para o servidor (exemplo com scp):



```text

scp -r ./publish user@SEU_SERVIDOR:/var/www/betre-leads-api

```



### 8.2) Rodar como serviço (systemd)



Criar arquivo de env:



```text

sudo nano /etc/betre-leads-api.env

```



Exemplo:



```text

ASPNETCORE_ENVIRONMENT=Production

ASPNETCORE_URLS=http://127.0.0.1:5001



ConnectionStrings__Default=Host=127.0.0.1;Port=5432;Database=crm_betre;Username=crm_betre;Password=...



CORS_ALLOWED_ORIGINS=https://betre.com.br,https://www.betre.com.br



CAPTCHA_BYPASS=false

CAPTCHA_SECRET=TURNSTILE_SECRET_AQUI



SMTP_HOST=smtp.seuprovedor.com

SMTP_PORT=587

SMTP_USERNAME=no-reply@betre.com.br

SMTP_PASSWORD=SENHA_AQUI

SMTP_FROM_NAME=BeTre

SMTP_FROM_EMAIL=no-reply@betre.com.br

SMTP_TO_LIST=contato@betre.com.br,comercial@betre.com.br
ACCESS_REQUEST_TO_LIST=comercial@betre.com.br



```



Criar service:



```text

sudo nano /etc/systemd/system/betre-leads-api.service

```



Conteúdo:



```text

[Unit]

Description=Crm_BeTre API

After=network.target



[Service]

WorkingDirectory=/var/www/betre-leads-api

ExecStart=/usr/bin/dotnet /var/www/betre-leads-api/BeTre.Leads.Web.dll

Restart=always

RestartSec=5

SyslogIdentifier=betre-leads-api

User=www-data

EnvironmentFile=/etc/betre-leads-api.env



# (Opcional) limites básicos

LimitNOFILE=65535



[Install]

WantedBy=multi-user.target

```



Subir o serviço:



```text

sudo systemctl daemon-reload

sudo systemctl enable betre-leads-api

sudo systemctl restart betre-leads-api

sudo systemctl status betre-leads-api

```



Logs do serviço:



```text

journalctl -u betre-leads-api -f

```



### 8.3) Nginx reverse proxy



Crie o site:



```text

sudo nano /etc/nginx/sites-available/betre-leads-api

```



Exemplo (HTTP):



```nginx

server {

&nbsp; listen 80;

&nbsp; server_name api.seudominio.com;



&nbsp; # Alinhar com a API (100 KB)

&nbsp; client_max_body_size 100k;



&nbsp; location / {

&nbsp;   proxy_pass http://127.0.0.1:5001;

&nbsp;   proxy_http_version 1.1;



&nbsp;   proxy_set_header Host $host;

&nbsp;   proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;

&nbsp;   proxy_set_header X-Forwarded-Proto $scheme;



&nbsp;   # Preserva Request-Id do cliente (se existir)

&nbsp;   proxy_set_header X-Request-Id $http_x_request_id;

&nbsp; }

}

```



Habilitar:



```text

sudo ln -s /etc/nginx/sites-available/betre-leads-api /etc/nginx/sites-enabled/

sudo nginx -t

sudo systemctl reload nginx

```



### 8.4) HTTPS (Certbot / Let’s Encrypt)



```text

sudo apt update

sudo apt install certbot python3-certbot-nginx -y

sudo certbot --nginx -d api.seudominio.com

```



---



## 9) Migrations em produção (estratégia recomendada)



Recomendação: aplicar migrations **antes** do restart/deploy (manual ou pipeline).



- ✅ Rodar `dotnet ef database update` a partir do código-fonte (CI/CD ou servidor com repo)

- ✅ Só depois publicar/reiniciar a API

- ❌ Evitar “auto-migration na inicialização” em produção (reduz previsibilidade e aumenta risco)



Comandos (no repo, apontando para o banco de PROD via env/secret):



```text

dotnet tool install --global dotnet-ef



dotnet ef database update \\

&nbsp; --project src/BeTre.Leads.Infrastructure \\

&nbsp; --startup-project src/BeTre.Leads.Web \\

&nbsp; --configuration Release

```



---



## 10) Troubleshooting



### 404 (rota errada)



- ✅ Correto: `POST /api/v1/leads`

- ❌ Incorreto: `/leads-post`, `/leads`, `/api/leads`, etc.



### 400 (Validation failed)



Causas comuns:



- `consentAccepted` não veio como `true`

- `captchaToken` ausente ou com menos de 10 chars

- `name` / `email` / `message` ausentes ou inválidos



> Observação: o validator espera `consentAccepted` **flat**, não existe objeto `consent`.



### 401 (Captcha validation failed)



- Token inválido/expirado/reutilizado

- Front não está enviando token correto do Turnstile

- Em DEV, use `CAPTCHA_BYPASS=true` e envie qualquer `captchaToken` com `>= 10 chars`



### 415 (Unsupported media type)



- Falta `Content-Type: application/json`



### 429 (Rate limit)



- Você excedeu **10 req/min por IP** no endpoint de leads



### CORS blocked (browser)



- Em PROD, se `CORS_ALLOWED_ORIGINS` não estiver definido, a API bloqueia tudo

- Verifique se a origem do front está **exatamente** na lista (incluindo `https://`)



### 307 redirect / loop HTTPS atrás do proxy



Garanta no Nginx:



- `proxy_set_header X-Forwarded-Proto $scheme;`



Se o proxy não repassar corretamente, a API pode entender que está em HTTP e redirecionar.



### Logs (Serilog)



- Arquivo: `logs/log-YYYYMMDD.txt` (no diretório da API/publish)

- systemd: `journalctl -u betre-leads-api -f`

- Use `X-Request-Id` para correlacionar request ↔ logs



---



## 11) Contribuição / padrões



### Commits (Conventional Commits)



- `feat: ...` (nova feature)

- `fix: ...` (correção)

- `chore: ...` (infra/ajustes)

- `test: ...` (testes)

- `docs: ...` (documentação)



### Branching (simples)



- `main`: produção

- `develop`: integração

- `feature/<nome>`: features

- `fix/<nome>`: correções



### Rodar testes



```text

dotnet test LeadsApi.sln -c Release

```



### Regras de saída (PR)



- Build passando

- Testes passando

- Sem segredos committados (`ConnectionStrings`, `SMTP_PASSWORD`, `CAPTCHA_SECRET`, etc.)

- README atualizado quando necessário

---

## CRM-003 - Autenticacao JWT / RBAC

A API usa JWT HS256 sem ASP.NET Identity completo. As senhas sao hasheadas com `PasswordHasher<T>` e o controle de acesso usa roles fixas:

- `Admin`
- `Comercial`
- `Leitura`

Variaveis JWT:

| Chave | Descricao | Obrigatorio | Observacao |
|---|---|:--:|---|
| `JWT_SECRET` | Chave HS256 para assinar tokens JWT | sim | Use valor forte com pelo menos 32 caracteres. |
| `JWT_ISSUER` | Issuer esperado/emitido no JWT | sim | Obrigatorio; validacao de issuer sempre ativa. |
| `JWT_AUDIENCE` | Audience esperado/emitido no JWT | sim | Obrigatorio; validacao de audience sempre ativa. |
| `JWT_EXPIRES_MINUTES` | Expiracao do access token em minutos | nao | Default: 15. |

Variaveis de seed admin:

| Chave | Descricao | Obrigatorio |
|---|---|:--:|
| `SEED_ADMIN_EMAIL` | E-mail do admin inicial | nao |
| `SEED_ADMIN_PASSWORD` | Senha do admin inicial | nao |
| `SEED_ADMIN_NAME` | Nome do admin inicial | nao |

No boot da API, se **nao houver nenhum usuario**, o seed cria as roles e (com
`SEED_ADMIN_EMAIL` + `SEED_ADMIN_PASSWORD`) o admin inicial. Se ja existir usuario, o seed
e pulado. Etapas do funil e catálogos comerciais vêm das migrations (`HasData`), nao do seed.

Configurar localmente com User Secrets:

```text
dotnet user-secrets set "JWT_SECRET" "uma-chave-com-pelo-menos-32-caracteres" --project src/BeTre.Leads.Web
dotnet user-secrets set "JWT_EXPIRES_MINUTES" "15" --project src/BeTre.Leads.Web
dotnet user-secrets set "SEED_ADMIN_EMAIL" "admin@betre.com.br" --project src/BeTre.Leads.Web
dotnet user-secrets set "SEED_ADMIN_PASSWORD" "SENHA_FORTE_AQUI" --project src/BeTre.Leads.Web
dotnet user-secrets set "SEED_ADMIN_NAME" "Admin BeTre" --project src/BeTre.Leads.Web
```

Gerar/aplicar migration:

```text
dotnet ef migrations add CRM003_AuthJwtRbac --project src/BeTre.Leads.Infrastructure --startup-project src/BeTre.Leads.Web
dotnet ef database update --project src/BeTre.Leads.Infrastructure --startup-project src/BeTre.Leads.Web
```

---

## CRM-013 - Estimates

O modulo de estimates permite dimensionar oportunidades com linhas por `LaborRole`, premissas e itens fora de escopo.

Regras atuais:

- `HourlyRateSnapshot` e resolvido pelo RateCard vigente em BRL no momento da criacao/edicao da linha.
- Alteracoes futuras no RateCard nao recalculam estimates ja salvas.
- `TotalHours` soma as horas das linhas.
- `TotalCost` soma `LineTotal` das linhas.
- `TotalPrice` existe para proposta futura e, enquanto nao houver regra explicita de margem/markup, e igual a `TotalCost`.
- Somente `Draft` pode ser editado; `Approved` e imutavel.
- `clone` copia a estimate para nova versao `Draft`.

Endpoints:

```text
GET /api/v1/estimates?page=1&pageSize=20&opportunityId=<guid>&status=Draft
GET /api/v1/estimates/{id}
POST /api/v1/opportunities/{id}/estimates
PUT /api/v1/estimates/{id}
POST /api/v1/estimates/{id}/approve
POST /api/v1/estimates/{id}/clone
```

---

## CRM-014 - Proposals

O modulo de proposals permite criar propostas comerciais em JSON, manualmente ou a partir de uma estimate, com itens customizados ou vinculados ao `ServiceCatalog`.

Regras atuais:

- Proposals sao versionadas por oportunidade.
- `Total` e sempre recalculado pela soma dos itens.
- `Draft` pode ser editada e enviada.
- `Sent` pode ser aceita ou rejeitada.
- `Accepted`, `Rejected` e `Expired` ficam imutaveis.
- `reject` exige motivo.
- `accept` sincroniza a opportunity relacionada para `Won` na mesma transacao.
- `reject` mantem a opportunity `Open` por padrao, permitindo nova proposta.
- `reject` pode marcar a opportunity como `Lost` quando `markOpportunityAsLost=true`.
- Nao ha PDF nesta etapa.

Endpoints:

```text
GET /api/v1/proposals?page=1&pageSize=20&opportunityId=<guid>&status=Draft
GET /api/v1/proposals/{id}
POST /api/v1/opportunities/{id}/proposals
POST /api/v1/proposals/from-estimate
PUT /api/v1/proposals/{id}
POST /api/v1/proposals/{id}/send
POST /api/v1/proposals/{id}/accept
POST /api/v1/proposals/{id}/reject
```

Payload manual:

```json
{
  "validUntil": "2026-05-31T00:00:00Z",
  "notes": "Proposta inicial",
  "items": [
    {
      "serviceCatalogItemId": null,
      "title": "Implementacao CRM",
      "description": "Setup e integracoes",
      "quantity": 2,
      "unitPrice": 1500
    }
  ]
}
```

Payload from-estimate:

```json
{ "estimateId": "<guid>" }
```

Payload reject:

```json
{
  "reason": "Budget indisponivel",
  "markOpportunityAsLost": false
}
```

Fluxo comercial de fechamento:

- `POST /api/v1/proposals/{id}/accept`: aceita apenas proposals `Sent`, preenche `AcceptedAt`, marca a opportunity como `Won` e registra AuditLog para proposal e opportunity.
- `POST /api/v1/proposals/{id}/reject`: rejeita apenas proposals `Sent`, preenche `RejectedAt` e `RejectedReason`; se `markOpportunityAsLost=true`, marca a opportunity como `Lost` com o mesmo motivo.
- As mudancas de proposal e opportunity acontecem em transacao unica, evitando fechamento parcial.

## CRM-023 - Agenda comercial e lembretes

Agenda do usuario autenticado:

- `GET /api/v1/activities/my-agenda?filter=overdue|today|upcoming|done|all&page=1&pageSize=20`
- A agenda retorna apenas atividades com `OwnerUserId` igual ao usuario autenticado.
- Datas e janelas de dia usam UTC.
- Atividade atrasada: `Status=Open`, `DueAt` preenchido e `DueAt < now UTC`.

Notificacoes internas:

- `GET /api/v1/notifications`: lista apenas notificacoes do usuario autenticado.
- `POST /api/v1/notifications/{id}/mark-read`: marca uma notificacao propria como lida.
- O job `ActivityReminderHostedService` cria um lembrete interno para atividades abertas atrasadas e evita duplicidade por usuario/atividade/tipo.
- Defina `ACTIVITY_REMINDERS_ENABLED=false` para pausar o job e `ACTIVITY_REMINDERS_INTERVAL_MINUTES` para ajustar a frequencia.

Automacoes de relacionamento (CRM-074):

- O job `RelationshipAutomationHostedService` manda felicitacao de aniversario a partir das datas cadastradas, respeitando template ativo, preferencia de comunicacao e endereco.
- **Vem desligado.** Diferente do lembrete de atividade, que so grava notificacao interna, este job manda e-mail para cliente — e um envio errado nao se desfaz. Ligue com `COMMUNICATION_AUTOMATION_ENABLED=true` num momento em que alguem esteja olhando.
- `COMMUNICATION_AUTOMATION_INTERVAL_MINUTES` ajusta a frequencia (padrao 60) e `COMMUNICATION_AUTOMATION_TIMEZONE` define que dia e hoje para quem recebe (padrao `America/Sao_Paulo`).
- A idempotencia nao depende do job rodar sozinho: a chave unica no banco cobre execucao concorrente e reinicio no meio. Detalhes em `docs/communication-automations.md`.

## CRM-024 - Politicas comerciais de preco

Estimates e proposals suportam politica comercial simples e reproduzivel:

- `TotalCost` / `totalCost`: custo base.
- `MarkupPercent`: percentual decimal, por exemplo `0.25` para 25%.
- `GrossPrice = TotalCost * (1 + MarkupPercent)`.
- `FinalPrice = GrossPrice - DiscountAmount + AdjustmentAmount`.
- `Currency` usa `BRL` por padrao para manter compatibilidade.
- `TotalPrice` em estimates e `Total` em proposals continuam existindo e refletem o valor final.

Templates comerciais:

- `GET /api/v1/pricing-templates`
- `GET /api/v1/pricing-templates/{id}`
- `POST /api/v1/pricing-templates`
- `PUT /api/v1/pricing-templates/{id}`
- `POST /api/v1/pricing-templates/{id}/deactivate`

## CRM-026 - Notas internas e anexos comerciais

Notas internas ficam vinculadas a entidades comerciais suportadas (`Lead`, `Company`, `Contact`, `Opportunity`, `Estimate`, `Proposal`) e entram na timeline por meio de AuditLog operacional.

Endpoints:

- `GET /api/v1/notes?entityType=Company&entityId=<guid>&page=1&pageSize=20`
- `POST /api/v1/notes`
- `GET /api/v1/attachments?entityType=Company&entityId=<guid>&page=1&pageSize=20`
- `POST /api/v1/attachments/metadata`

Anexos registram apenas metadados (`fileName`, `contentType`, `sizeBytes`, `storageKey` ou `externalReference`), sem upload binario nem acoplamento a provider de storage. Leitura exige `Admin`, `Comercial` ou `Leitura`; criacao exige `Admin` ou `Comercial`.

Login:

```text
curl -X POST "http://localhost:5230/api/v1/auth/login" \
  -H "Content-Type: application/json" \
  -d '{ "email": "admin@betre.com.br", "password": "SENHA_FORTE_AQUI" }'
```

Use o `accessToken` retornado como Bearer:

```text
Authorization: Bearer <accessToken>
```

No Swagger (somente Development), clique em **Authorize** e informe `Bearer <accessToken>`.

## CRM-027 - LGPD operacional

Endpoints administrativos LGPD:

- `GET /api/v1/lgpd/data-subjects/export?email=<email>` consolida dados estruturados encontrados em `Leads`, `Contacts` e vinculos operacionais com `Companies`, `Opportunities` e `Activities`.
- `POST /api/v1/lgpd/anonymize` anonimiza dados pessoais estruturados por e-mail, preservando relacionamentos comerciais e integridade referencial.
- `GET /api/v1/lgpd/retention-policies` exibe a politica efetiva de retencao por entidade/tipo de dado.

Exemplo de anonimizacao:

```json
{
  "email": "titular@example.com",
  "reason": "Solicitacao LGPD validada",
  "scope": {
    "leads": true,
    "contacts": true,
    "activities": false
  }
}
```

Politica adotada:

- apenas `Admin` acessa os endpoints LGPD;
- auditoria registra exportacao e anonimizacao com hash do e-mail, sem persistir o e-mail cru no AuditLog LGPD;
- a anonimizacao substitui nome/e-mail por valores anonimos e limpa telefone, WhatsApp, IP e User-Agent quando aplicavel;
- texto livre de `Activities` so e anonimizado quando `scope.activities=true`; nao ha NLP ou remocao automatica de observacoes livres;
- AuditLog tecnico e historico comercial nao sao removidos fisicamente.

Por padrao, novos endpoints exigem autenticacao por `FallbackPolicy`. Continuam anonimos explicitamente:

- `POST /api/v1/leads`
- `POST /api/v1/auth/login`
- `GET /health/live`
- `GET /health/ready`

## CRM-029 - Hardening de dependencias e warnings tecnicos

Dependencias vulneraveis devem ser revisadas com:

```text
dotnet list LeadsApi.sln package --vulnerable
```

Decisao atual:

- `MailKit` foi atualizado para `4.16.0` para remover advisory `NU1902`.
- `OpenTelemetry.Exporter.OpenTelemetryProtocol` foi atualizado para `1.15.3` para remover advisories `NU1902`.
- Nao foi feito upgrade massivo de EF Core, Serilog ou ASP.NET para major version mais nova nesta etapa.
- Warnings `CS1591` de XML docs permanecem suprimidos de forma intencional no projeto Web por meio de `<NoWarn>$(NoWarn);1591</NoWarn>`, porque o XML gerado e usado pelo Swagger, mas a manutencao de comentarios XML completos em todos os controllers/DTOs fica fora do escopo atual.
- Evite rodar comandos com `-p:NoWarn=...` sem preservar `$(NoWarn)`, pois isso sobrescreve a supressao intencional do projeto e pode reintroduzir ruido de `CS1591`.

Comandos esperados para validacao:

```text
dotnet restore LeadsApi.sln
dotnet list LeadsApi.sln package --vulnerable
dotnet build LeadsApi.sln -v:minimal
dotnet test LeadsApi.sln -v:minimal
```

---

## CRM-015 - Hardening, concorrencia e retencao

Entidades criticas de CRM usam concorrencia otimista por `rowversion` e retornam `rowVersion` nos DTOs de leitura. Em updates, envie o `rowVersion` recebido anteriormente para detectar alteracoes concorrentes; quando houver conflito, a API retorna `409` com codigo `concurrency_conflict`.

Soft delete esta habilitado para `Companies`, `Contacts`, `Opportunities`, `Estimates`, `Proposals` e `Leads` por meio de `IsDeleted`/`DeletedAt` e filtros globais do EF Core. Indices de apoio foram adicionados para os filtros e unicidades afetadas por soft delete.

Retencao de dados sensiveis de leads:

- `ClientIp` e `ClientUserAgent` sao limpos apos `LEAD_SENSITIVE_RETENTION_DAYS` dias.
- `LGPD_RETENTION_LEAD_CLIENT_METADATA_DAYS` pode sobrescrever a retencao de `ClientIp`/`ClientUserAgent` sem quebrar a configuracao legada.
- O job roda uma vez por dia via hosted service quando a retencao efetiva e maior que zero.
- Defina `LEAD_SENSITIVE_PURGE_ENABLED=false` para pausar o purge.
- Cada execucao com dados alterados registra audit log com action `SensitiveDataPurged`.

Gerar/aplicar migration:

```text
dotnet ef migrations add CRM015_Hardening --project src/BeTre.Leads.Infrastructure --startup-project src/BeTre.Leads.Web
dotnet ef database update --project src/BeTre.Leads.Infrastructure --startup-project src/BeTre.Leads.Web
```

---

## CRM-004 - Auditoria base / AuditLogs

A API registra eventos de auditoria em `crm.AuditLogs` para rastreabilidade operacional. Cada log guarda:

- `OccurredAt` em UTC
- ator autenticado (`ActorUserId` e snapshot `ActorEmail`, quando houver)
- `Action`, `EntityType` e `EntityId`
- `RequestId` a partir do header `X-Request-Id` ou valor gerado pelo middleware
- `TraceId` do pipeline ASP.NET/Activity
- `Ip` e `UserAgent` como campos opcionais
- snapshots opcionais em JSON: `OldValuesJson`, `NewValuesJson`, `MetadataJson`

Politica de dados sensiveis:

- `Ip` e `UserAgent` sao persistidos apenas quando disponiveis e nao devem ser expandidos com enriquecimento adicional.
- Evite gravar senhas, tokens, documentos, dados financeiros ou payloads completos em `MetadataJson`, `OldValuesJson` ou `NewValuesJson`.
- Para consultas e troubleshooting, prefira correlacionar por `RequestId` e `TraceId`.

Eventos auditados nesta etapa:

- `Login`
- `AdminCheck`

Consulta de auditoria:

```text
GET /api/v1/audit-logs?page=1&pageSize=20&entityType=Auth&entityId=<id>&actorUserId=<guid>&from=2026-04-01T00:00:00Z&to=2026-04-30T23:59:59Z&action=Login&sortBy=occurredAt&sortDir=desc
```

RBAC:

- `Admin`: pode consultar audit logs.
- `Leitura`: pode consultar audit logs.
- `Comercial`: nao consulta audit logs.

Gerar/aplicar migration:

```text
dotnet ef migrations add CRM004_AuditLogs --project src/BeTre.Leads.Infrastructure --startup-project src/BeTre.Leads.Web
dotnet ef database update --project src/BeTre.Leads.Infrastructure --startup-project src/BeTre.Leads.Web
```

---

## CRM-020 - Deduplicacao e merge

A API expoe candidatos de duplicidade e merge controlado para Leads, Companies e Contacts. A deteccao usa regras objetivas e auditaveis:

- Leads: e-mail, telefone normalizado por digitos, nome normalizado + company normalizada.
- Companies: CNPJ normalizado por digitos, nome normalizado, trade name normalizado.
- Contacts: e-mail por company, telefone/WhatsApp normalizados por digitos, nome normalizado + companyId.

Normalizacao aplicada: trim, lower case, remocao de espacos duplicados, remocao simples de acentos em textos e somente digitos para CNPJ/telefones.

Endpoints de consulta:

```text
GET /api/v1/admin/leads/duplicates?leadId=<guid>
GET /api/v1/companies/duplicates?companyId=<guid>
GET /api/v1/contacts/duplicates?contactId=<guid>
```

Endpoints de merge:

```text
POST /api/v1/admin/leads/{winnerId}/merge
POST /api/v1/companies/{winnerId}/merge
POST /api/v1/contacts/{winnerId}/merge
```

Payload de merge:

```json
{
  "loserId": "22222222-2222-2222-2222-222222222222",
  "fieldStrategy": {
    "name": "preferNonEmpty",
    "email": "winner",
    "phone": "preferNonEmpty"
  },
  "notes": "Same record registered twice."
}
```

Estrategias aceitas por campo: `winner`, `loser`, `preferNonEmpty`. Quando uma estrategia nao e informada, a API usa `preferNonEmpty`.

Regras operacionais:

- O merge e transacional.
- Nao e permitido fazer merge do registro com ele mesmo.
- O registro perdedor e preservado via soft delete.
- Relacionamentos comerciais relevantes sao reatribuidos ao vencedor.
- Todo merge gera AuditLog com IDs envolvidos, campos consolidados e total de relacionamentos reatribuidos.

RBAC:

- Consulta de candidatos: `Admin`, `Comercial`, `Leitura`.
- Merge: `Admin`, `Comercial`.



