# Codex handoff - Crm_BeTre

Atualizacao operacional curta - 2026-06-25:

- LeadsApi publicado: `f618f44` (`feat: add opportunity commercial timeline`).
- LeadsWeb publicado: `de89f94` (`feat: improve crm dashboard and timeline experience`).
- Migration aplicada e validada: `20260625170337_CRM033_OpportunityCommercialTimeline`; `crm.OpportunityTimelineEvents` presente e `__EFMigrationsHistory` com count 1.
- Backups criados: banco `/var/backups/betre/database/BeTreLeads-before-CRM033-20260625-210245.bak`; API `/var/backups/betre/leadsapi/betre-leads-api-before-CRM033-20260625-210245.tar.gz`; frontend `/var/backups/betre/leadsweb/leadsweb-before-CRM033-timeline-20260625-210245.tar.gz`.
- Deploy coordenado concluido em producao: `https://api.betre.com.br` e `https://crm.betre.com.br`.
- Smokes pela VPS: `betre-leads-api` ativo; health local/publico OK; CRM `/login`, `/app/dashboard`, `/about`, `business-info.json` em 200; `nginx -t` aprovado; bundle sem `localhost`/`127.0.0.1`.
- Validacoes locais: backend build Release e 136 testes OK; frontend lint/build e 307 testes OK.
- Entregas: tutorial por usuario+versao, dashboard clean/completo com quick actions, busca global sem loader global, sidebar recolhivel, ajustes de tabs/cores/foco/mobile, timeline comercial de oportunidade e historico de PDF de proposta.
- Pendencia real: warning de budget em `src/app/features/opportunities/pages/opportunities-board/opportunities-board.scss` excede 8 kB em 151 bytes.
- Nao copiar nem versionar `PRIVATE_INFRA_HANDOFF.local.md`; nao registrar credenciais.

Atualizado em: 2026-06-19

Fonte principal para retomar o projeto. Leia também `HANDOFF_FRONTEND.md`, `FRONTEND_GAPS.md` e, para operações privadas, `PRIVATE_INFRA_HANDOFF.local.md`.

## 1. Estado real dos repositórios

| Repo | Branch | HEAD local | origin/main | Estado antes desta atualização |
|---|---|---|---|---|
| LeadsWeb | `main` | `59dc280` (aplicação publicada) | enviado para `origin/main` | limpo após commit |
| LeadsApi | `main` | `87b044b` (aplicação publicada) | enviado para `origin/main` | limpo após commit |

- Frontend e backend foram publicados juntos em produção em 2026-06-19, 15:42 -03:00.
- Migration mais recente: `20260619175031_CRM032_LoginLockout`, aplicada e validada em produção.
- `CRM032` foi aplicada após backup e confirmada em `__EFMigrationsHistory`; a tabela e os dois índices também foram validados.
- `ProposalSection.type=RichText`, exclusão de usuário e respostas `429` de autenticação constam no cliente HTTP.

## 2. Arquitetura e regras

### Frontend

- Angular 21 standalone, rotas lazy em `src/app/app.routes.ts`.
- `core`: auth, guards, interceptors, loading, preferências, navegação, API gerada e tutoriais.
- `shared`: UI reutilizável, filtros, tabelas, estados, dialogs, moeda e conteúdo rico.
- `features`: módulos do CRM; `layouts`: shell autenticado.
- Tema escuro BeTre, PT-BR, desktop e mobile. Reusar componentes existentes antes de criar variações.
- Reactive Forms; estados loading/error/empty padronizados; seletores estáveis `data-tour` nos tours.

### Backend

- .NET 8, ASP.NET Core, EF Core e SQL Server.
- Projetos principais: Web, Application, Domain, Infrastructure .
- JWT/RBAC, refresh token, auditoria, SMTP via MimeKit, health checks e migrations EF.
- Backend é autoridade para regras comerciais, precificação, exclusões e operações sensíveis.

### Cliente HTTP

- Chamadas: `LeadsWeb/src/app/core/api/generated`.
- Alteração de endpoint ajusta o serviço e o modelo nesse diretório, no mesmo ciclo da API.

## 3. Estado funcional atual

### Operação e CRM

- Painel com Minha operação, Visão CRM e Pipeline; filtros, cards e leituras mobile revisados.
- Leads, empresas, contatos e oportunidades com CRUD, ownership, filtros e detalhes responsivos.
- Pipeline em Kanban, reorder de etapas, agrupamentos, métricas e alternativa mobile sem depender de drag-and-drop.
- Atividades com semana/lista/atrasadas, agenda e follow-ups; calendário mobile revisado.
- Tabelas densas reduzem colunas no mobile e preservam detalhe completo na rota de entidade.

### Comercial

- Estimativas, propostas, catálogo, papéis de trabalho e tabela de preços funcionais.
- `currency-select` e `money-input` aplicam moeda/máscara em estimativas, propostas, oportunidades e rate card.
- Propostas possuem desconto/ajuste, flags de visibilidade, itens, seções adicionais e resumo financeiro.
- Editor rico de seções suporta headings, negrito, itálico, listas e tabelas editáveis; `rich-content` renderiza no detalhe e o backend renderiza no documento.
- Envio de proposta por e-mail usa HTML de mensagem e PDF anexado. O PDF tenta renderizar o HTML comercial por Edge/Chrome/Chromium e usa fallback simples se o navegador não estiver disponível.
- Dependência operacional: configurar `BETRE_PDF_BROWSER_PATH` quando autodetecção não localizar o executável.

### Administração e conta

- Usuários: criar/editar, ativar/desativar, resetar senha e excluir definitivamente.
- Exclusão definitiva: UI oculta a ação para o próprio usuário e para Admin; backend repete as validações; sucesso redireciona para `/app/users` e registra auditoria.
- Autoexclusão não está implementada na administração. Configurações apenas informa o caminho/solicitação; confirmação de exclusão da própria conta por e-mail continua pendente.
- Criação de usuário e fluxos de e-mail usam `MimeKit 4.16.0`; SMTP precisa estar configurado no ambiente.
- Configurações permitem solicitar alteração de e-mail; a API envia a solicitação à equipe e audita `EmailChangeRequest`.
- Etapas, categorias, auditoria e LGPD estão funcionais e responsivos.
- Loading global centraliza halo e marca. Botões seguem `ui-button`/componentes compartilhados.
- Tutoriais: onboarding versionado por usuário/navegador, tour global/contextual e reabertura pelo header.

## 4. Histórico recente confirmado

| Data | LeadsWeb | LeadsApi | Conteúdo / publicação |
|---|---|---|---|
| 2026-06-12 | `2489319` | `ed46096` | UI responsiva, etapas e seções; publicado. |
| 2026-06-12 | `ae9edf3` | - | onboarding e tutoriais; publicado. |
| 2026-06-14 | `495be05` (+ docs `5b503ef`) | `31ddbdd` | expansão operacional/comercial; deploy registrado. |
| 2026-06-18 | `eb4d191` | `e93d6ff` | UX/mobile, moeda/RichText, estabilização de propostas/e-mail. |
| 2026-06-18 | `feb9549` | `2b150ae` | refinamento do editor/detalhe de usuário, PDF por e-mail e regras de exclusão; publicado em produção. |
| 2026-06-19 | `59dc280` | `87b044b` | hardening de sessão/auth, lockout CRM032, sanitização RichText, CSP e refinos visuais; publicado em produção. |

Os HEADs locais e remotos estão na última linha. Não inventar commits posteriores: confirmar com Git.

## 5. Produção e deploy

- CRM: `https://crm.betre.com.br`
- API: `https://api.betre.com.br`
- Landing preservada: `https://www.betre.com.br` e `https://betre.com.br`
- API local VPS: `http://127.0.0.1:5001`
- Serviço: `betre-leads-api.service`
- Frontend: `/var/www/leadsweb`
- Backend: `/var/www/betre-leads-api`
- Backups: `/var/backups/betre`

Scripts oficiais bash/rsync são preferenciais quando suportados. No Windows sem `rsync`, usar `.tgz + scp + ssh`. O script legado do workspace `.deploy-betre-crm.sh` espera `/tmp/leadsapi.tar.gz` e `/tmp/leadsweb.tar.gz`. A rodada de 2026-06-18 usou OpenSSH nativo com `SSH_ASKPASS` temporário, sem instalar ferramentas. O script pode concluir o deploy e falhar no fim por CRLF em `wait_health\r`; confirmar manualmente pela VPS.

Smoke mínimo:

```bash
systemctl status betre-leads-api --no-pager
curl -fsS http://127.0.0.1:5001/health/live
curl -fsS http://127.0.0.1:5001/health/ready
curl -fsS https://api.betre.com.br/health/live
curl -I https://crm.betre.com.br/login
sudo nginx -t
```

Na última publicação conhecida, serviço, health local/remoto e Nginx passaram pela VPS. A máquina local pode bloquear os domínios públicos por filtro corporativo; isso não prova falha de produção.

## 6. Validação recomendada

Frontend:

```powershell
cd C:\Users\luis.rosa\Documents\02.PESSOAL\06_PROJETOS_PESSOAIS\LeadsWeb
npm.cmd run lint
npm.cmd run build
npm.cmd test -- --watch=false
git diff --check
```

Backend:

```powershell
cd C:\Users\luis.rosa\Documents\02.PESSOAL\06_PROJETOS_PESSOAIS\LeadsApi
dotnet build
dotnet build -c Release
dotnet test
git diff --check
```

Resultados de 2026-06-19: lint/build frontend passaram; build Release backend e 134 testes passaram; smoke de produção pela VPS aprovou API, CRM, assets, landing, Nginx e serviço. Ver `docs/frontend/TESTING.md` e `LeadsApi/docs/qa/system-validation-report.md`.

## 7. Próximos passos

1. Executar E2E autenticado e smoke SMTP/PDF em homologação com massa descartável.
2. Validar PDF comercial real e `BETRE_PDF_BROWSER_PATH` no ambiente controlado.
3. Inspecionar console CSP em navegador e remover `unsafe-inline` somente com nonce/hash testado.
4. Cobrir mobile/dark mode com regressão visual e acessibilidade.
5. Executar os gaps vivos em `FRONTEND_GAPS.md`, sem reabrir itens concluídos.

## 8. Segurança

- Nunca versionar `PRIVATE_INFRA_HANDOFF.local.md`; `*.local.md` está ignorado.
- Nunca imprimir SSH, SMTP, JWT, connection string, token ou `.env` completo.
- Na VPS, não usar `cat /etc/betre-leads-api.env`; listar apenas nomes das chaves.
- Se segredo aparecer em chat/log, registrar recomendação de rotação no handoff privado sem copiar o valor.

### Hardening local de 2026-06-19

- Access token removido do armazenamento persistente; sessão restaura pelo refresh token HttpOnly.
- Auth público possui rate limit por IP e lockout persistente por HMAC do identificador, com janelas progressivas de 15/30/60 minutos e auditoria `LoginBlocked` sem e-mail bruto.
- RichText possui allowlist frontend/backend; conteúdo executável, embeds e atributos são removidos.
- CAPTCHA/CORS base ficaram deny-by-default; `FRONTEND_BASE_URL` substitui URL de login hardcoded.
- Headers de segurança foram adicionados à API e ao Nginx do CRM; CSP precisa de smoke em homologação antes de deploy.
- Higiene e preparação de ZIP: `docs/maintenance/REPOSITORY_HYGIENE.md`.

### Deploy de segurança - 2026-06-19

- Commits publicados: LeadsWeb `59dc280`; LeadsApi `87b044b`.
- Backup SQL: `/var/backups/betre/database/BeTreLeads-before-CRM032-20260619-183227.bak`.
- Backup API: `/var/backups/betre/leadsapi/betre-leads-api-before-CRM032-20260619-183517.tar.gz`.
- Backup Web: `/var/backups/betre/leadsweb/leadsweb-before-security-hardening-20260619-184255.tar.gz`.
- CRM032 validada no histórico EF, com tabela e dois índices presentes.
- API local/pública, CRM, login, dashboard e landing retornaram 200; Nginx passou e o serviço ficou ativo sem evento crítico recente.
