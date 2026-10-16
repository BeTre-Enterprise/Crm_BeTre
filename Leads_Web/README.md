# Crm_BeTre Web

## Estado atual

O frontend esta em producao em `https://crm.betre.com.br` e consome `https://api-crm.betre.com.br`.

A rodada de junho de 2026 consolida:

- identidade visual responsiva para desktop e celular nos formularios, listas e detalhes principais;
- ajustes mobile de filtros, tabelas, cards, calendario, pipeline, notificacoes e menus de perfil;
- componentes reutilizaveis de moeda e valor monetario com mascara, locale e seletor de moeda;
- editor rico para secoes adicionais de propostas, com texto formatado, listas e tabelas simples;
- reordenacao por drag and drop das etapas do funil;
- secoes adicionais configuraveis em propostas;
- correcoes de filtros de auditoria, detalhes de proposta e avisos indevidos em estimativas;
- refinamento de LGPD, oportunidades, estimativas, propostas, rate card, catalogo, perfil e configuracoes;
- solicitacao de alteracao de e-mail da conta em Configuracoes, enviada para atendimento BeTre pela API;
- onboarding guiado no primeiro acesso e tours contextuais por modulo, com central de ajuda no header;

A migration backend `20260611123247_CRM030_StageOrderingAndProposalSections` e a API compativel
ja estao publicadas. O sistema de tutoriais usa persistencia local versionada por usuario e
nao exige alteracao de secrets ou contrato backend nesta rodada.

Frontend operacional do CRM comercial da BeTre. O app e um workspace autenticado para operacao comercial, pipeline, agenda, pricing, propostas, administracao e compliance. O site publico oficial continua sendo `https://www.betre.com.br`; este repositorio nao e uma landing page.

## Stack

- Angular standalone 21
- TypeScript strict
- Angular Router com lazy loading por feature
- SCSS global com tokens de tema BeTre
- Cliente HTTP em `src/app/core/api/generated`
- ESLint, Prettier e Vitest pelo builder do Angular
- Playwright para E2E dos fluxos comerciais criticos

## Requisitos

- Node.js 24+
- npm 11+
- Backend `LeadsApi` rodando para uso local integrado
- Browser Chromium do Playwright para E2E (`npm run e2e:install`)

## Instalar

```powershell
npm ci
```

Use `npm ci` para instalação limpa e reproduzível. Para validar, remova antes `node_modules`, `dist` e `.angular/cache`.

## Rodar localmente

```powershell
npm start
```

O app sobe em `http://localhost:4200`.

Configure a URL da API em:

```text
src/environments/environment.ts
src/environments/environment.development.ts
```

Valor local padrao:

```ts
apiBaseUrl: 'https://localhost:7116';
```

## Comandos principais

```powershell
npm run lint
npm run format:check
npm run build
npm test -- --watch=false
```

E2E:

```powershell
npm run e2e:install
$env:E2E_EMAIL="admin@betre.local"
$env:E2E_PASSWORD="senha-do-usuario"
$env:E2E_API_URL="http://127.0.0.1:5230"
npm run e2e
```

## Estrutura principal

```text
src/app/
  core/       singletons, auth, guards, interceptors, API config e navegacao
  shared/     componentes, pipes, diretivas e utilitarios reutilizaveis
  features/   modulos de negocio lazy-loaded
  layouts/    shells autenticados e estruturas de pagina

test/
  helpers/    stubs compartilhados dos unitarios
  unit/       specs Vitest (espelham src/app)
  e2e/        Playwright (helpers + specs)
```

Aliases:

```text
@core/*
@shared/*
@features/*
@layouts/*
@env/*
@testing/*
```

Guias completos:

- Arquitetura final: `docs/frontend/ARCHITECTURE.md`
- Matriz de modulos: `docs/frontend/MODULE_MATRIX.md`
- Documento legado/complementar: `docs/architecture.md`

## Cliente HTTP

As chamadas ficam em `src/app/core/api/generated`. Cada método informa a URL, os parâmetros e o tipo da resposta. As telas usam esses serviços; o backend responde com o objeto.

Quando um endpoint mudar, ajuste o serviço e o modelo correspondentes nesse diretório. Detalhes: `docs/api-client.md`.

## Auth e RBAC

Fluxo atual:

- `POST /api/v1/auth/login`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/logout`
- `GET /api/v1/auth/me`
- JWT salvo por `TokenStorageService` em `localStorage`
- `AuthService` centraliza usuario, sessao, bootstrap autenticado e logout
- `authGuard` protege rotas autenticadas
- `capabilityGuard` protege rotas por `route.data.capabilities`

Papeis descrevem quem a pessoa e no time:

- `Admin`
- `GestorComercial`
- `Comercial`
- `Leitura`

O que a interface oferece vem do mapa de capabilities enviado pelo backend em
`/auth/login` e `/auth/me`, nao do papel. `npm run capabilities:check` reprova decisao de
interface tomada por papel.

Detalhes: `docs/frontend/AUTH_RBAC.md`, `docs/auth-session.md` e `docs/architecture.md`.

## Padrões de UI

Use os componentes shared antes de criar UI nova:

- `PageHeader`
- `FilterBar`
- `DataTableShell`
- `EmptyState`, `LoadingState`, `ErrorState`
- `StatusBadge`
- `MoneyValue`, `DateTimeValue`
- `ConfirmDialog`
- `FormErrorSummary`
- `TutorialHub`
- `CurrencySelect`
- `MoneyInput`
- `RichTextEditor`
- `RichContent`

Listagens devem preservar filtros relevantes em query params. Formularios devem usar Reactive Forms, validação visivel por campo e `FormErrorMapper` para erros da API.

Campos monetarios devem usar `MoneyInput` e, quando a entidade suportar moeda, `CurrencySelect`. Evite inputs numericos crus para valores comerciais: isso garante mascara, simbolo, consistencia visual e comportamento responsivo.

Secoes adicionais de propostas devem usar `RichTextEditor`; a renderizacao de detalhe usa `RichContent`. O formato persistido e texto enriquecido simples para continuar compativel com PDF/HTML gerados pela API.

Detalhes: `docs/design-system.md`, `docs/design-system-catalog.md`, `docs/operational-polish.md` e
`docs/frontend/TUTORIALS.md`.

## Testes

Unit/smoke:

```powershell
npm test -- --watch=false
```

E2E:

```powershell
npm run e2e
```

A suite E2E usa API real e cria massa com prefixo `E2E`. Use ambiente descartavel ou homologacao.

Detalhes: `docs/frontend/TESTING.md`, `docs/testing.md` e `docs/e2e.md`.

## Deploy em VPS

O guia operacional para publicar o CRM em `crm.betre.com.br` fica em:

```text
docs/deploy/VPS_DEPLOY.md
```

Arquivos auxiliares:

- `deploy/scripts/deploy-leadsweb.sh`
- `deploy/nginx/crm.betre.com.br.conf`

## Higiene de repositório

Não versionar artefatos locais ou gerados por execução:

- `node_modules/`
- `dist/`
- `.angular/`
- `coverage/`
- `playwright-report/`
- `test-results/`
- caches temporários e logs locais

## Contribuir

Fluxo padrao:

1. Atualize `main`.
2. Crie branch no padrao da issue.
3. Implemente mantendo codigo de dominio dentro da feature.
4. Reuse `shared` para padroes transversais.
5. Rode checks locais.
6. Abra PR citando a issue, comandos executados e decisoes relevantes.

Guia completo e checklist: `docs/contributing.md`.

## Docs por modulo

- Handoff tecnico final: `docs/ai/HANDOFF_FRONTEND.md`
- Gaps atuais: `docs/ai/FRONTEND_GAPS.md`
- Arquitetura frontend: `docs/frontend/ARCHITECTURE.md`
- Matriz de modulos: `docs/frontend/MODULE_MATRIX.md`
- API client: `docs/frontend/API_CLIENT.md`
- Auth/RBAC: `docs/frontend/AUTH_RBAC.md`
- Testes: `docs/frontend/TESTING.md`
- Tutoriais e onboarding: `docs/frontend/TUTORIALS.md`
- Dashboard: `docs/dashboard.md`
- Leads: `docs/leads.md`
- Companies: `docs/companies.md`
- Contacts: `docs/contacts.md`
- Opportunities e board: `docs/opportunities.md`
- Activities: `docs/activities.md`
- Notifications: `docs/notifications.md`
- Timeline, notas e anexos: `docs/entity-context.md`
- Datas importantes e preferências de comunicação: `docs/relationship.md`
- Templates e automações de relacionamento: `docs/communication-admin.md`
- Estimates: `docs/estimates.md`
- Proposals: `docs/proposals.md`
- Pricing templates: `docs/pricing-templates.md`
- Service catalog: `docs/service-catalog.md`
- Labor roles e rate card: `docs/rate-card.md`
- Users: `docs/users.md`
- Opportunity stages: `docs/opportunity-stages.md`
- Audit logs: `docs/audit-logs.md`
- LGPD: `docs/lgpd.md`
- Public lead helper: `docs/public-lead-capture.md`
