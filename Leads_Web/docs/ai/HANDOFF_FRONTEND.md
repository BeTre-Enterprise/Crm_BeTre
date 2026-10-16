# Handoff frontend - LeadsWeb

Atualizacao curta - 2026-06-25:

- Commit funcional publicado: `de89f94` (`feat: improve crm dashboard and timeline experience`).
- Producao atualizada em `https://crm.betre.com.br` junto da API `f618f44` e migration CRM033.
- Dashboard ganhou modo clean/completo, quick actions e visual menos poluido.
- Tutorial/onboarding agora respeita persistencia por usuario + versao e nao reabre repetidamente na mesma versao.
- Busca global usa loading local/discreto e pula o loader global.
- Sidebar desktop ficou recolhivel, com preferencia no navegador e grupos de navegacao mais sucintos.
- Timeline comercial de oportunidade e visao de projetos na empresa consomem o cliente HTTP.
- Propostas passam a usar endpoint de PDF no cliente; PDF fica rastreavel no historico quando exportado/enviado pela API.
- Mobile recebeu ajustes de colunas em Leads, Contatos e Estimativas; tabs, foco, contraste e touch targets foram revisados.
- Validacoes: `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test -- --watch=false` e `git diff --check` passaram.
- Pendencia: warning de budget em `opportunities-board.scss` excede 8 kB em 151 bytes.

Atualizado em: 2026-06-19

## Estado

- Repo: `LeadsWeb`, branch `main`.
- Commit da aplicação publicado: `59dc280` (`feat: harden crm frontend security`).
- Produção: `https://crm.betre.com.br`; API: `https://api.betre.com.br`.
- Estado anterior à atualização dos docs: limpo.
- Angular 21 standalone, tema escuro BeTre e suporte desktop/mobile.

## Entregas recentes

- Sessão endurecida: access token somente em memória, restauração por refresh cookie HttpOnly e limpeza de token legado.
- RichText sanitizado por allowlist no editor/renderização e novamente pelo backend.
- Assets de marca centralizados; Admin Users e alteração de e-mail usam o cliente HTTP.
- `UserDto` declara os campos sempre retornados; apenas `updatedAt` permanece opcional.
- Playwright foi adaptado ao token em memória e ganhou cenários de refresh, RichText/tabela/CSP e exclusão descartável.

- Responsividade geral de painel, filtros, cards, tabelas, empresas, contatos, oportunidades, pipeline, atividades, estimativas, propostas, auditoria e telas de detalhe/formulário.
- Tabelas móveis com informação essencial e acesso ao detalhe; alternativas móveis para reorder/drag-and-drop.
- `currency-select` e `money-input` com moeda, símbolo e máscara em fluxos monetários.
- Editor `rich-text-editor` com texto, estilos, listas e tabela editável; `rich-content` no detalhe da proposta.
- Formulário de proposta reorganizado: moeda, desconto/ajuste, descrições e flags de visibilidade.
- Detalhe de usuário reorganizado; exclusão disponível somente quando não é o próprio usuário nem Admin; redirecionamento para `/app/users` no sucesso.
- Solicitação de alteração de e-mail em Configurações.
- Loading global centralizado e revisão de botões.
- Onboarding/tours globais e contextuais, acessíveis pelo header.

## Componentes e padrões

- Reusar `PageHeader`, `FilterBar`, `DataTableShell`, states, dialogs, `ui-button`, status badges e avatares.
- Monetário: `src/app/shared/ui/currency-select` e `money-input`.
- Conteúdo rico: `src/app/shared/ui/rich-text-editor` e `rich-content`.
- Datas/moeda PT-BR; timezone por `UserPreferencesService`.
- Reactive Forms. Chamadas HTTP ficam em `src/app/core/api/generated`.
- Mobile: reduzir densidade, evitar tabelas espremidas e manter ações fecháveis sem cobrir o acionador.

## Cliente HTTP

- Chamadas: `src/app/core/api/generated`.
- `AdminUsersService` usa esse cliente. A alteração de e-mail usa `requestEmailChange` e envia `requestedEmail`.

## Validação

```powershell
npm.cmd run lint
npm.cmd run build
npm.cmd test -- --watch=false
git diff --check
```

- Build de produção passou novamente antes do deploy de 2026-06-19.
- Nesta rodada, lint, build e 307 testes frontend passaram; o backend também passou em Debug, Release e nos 134 testes.

## Deploy

- Scripts oficiais: `deploy/scripts`.
- Frontend VPS: `/var/www/leadsweb`.
- Fallback Windows: `.tgz + scp + ssh`; detalhes em `docs/deploy/VPS_DEPLOY.md`.
- Último deploy: 2026-06-19 15:42 -03:00, frontend `59dc280`, junto do backend `87b044b` e CRM032 aplicada.
- Backup Web: `/var/backups/betre/leadsweb/leadsweb-before-security-hardening-20260619-184255.tar.gz`.
- Smoke pela VPS: `/`, `/login`, `/app/dashboard`, assets iniciais, API e landing aprovados; CSP e headers presentes.

## Próxima rodada

1. Revisar serviços e modelos em `src/app/core/api/generated` no mesmo ciclo da API.
2. Testar E2E de propostas/RichText/exclusão e SMTP.
3. Regressão visual mobile/dark mode, CSP em homologação e acessibilidade.
4. Validar PDF comercial real em produção.
