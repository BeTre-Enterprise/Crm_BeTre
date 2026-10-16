# Gaps vivos - Crm_BeTre

Atualizacao curta - 2026-06-25:

- Concluido nesta rodada: tutorial por usuario+versao, dashboard clean/completo, quick actions, busca global sem loader global, sidebar recolhivel, ajustes mobile em Leads/Contatos/Estimativas, timeline comercial CRM033 e publicacao coordenada backend/frontend.
- Pendente real novo: reduzir `src/app/features/opportunities/pages/opportunities-board/opportunities-board.scss`; build passa, mas o budget de 8 kB foi excedido em 151 bytes.
- Pendente de validacao visual: executar regressao mobile/dark mode com screenshots nas rotas principais depois da publicacao.

Atualizado em: 2026-06-19. Manter somente pendências reais.

| Prioridade | Área | Gap real | Próxima ação |
|---|---|---|---|
| Alta | Proposal PDF | PDF por e-mail depende de Edge/Chrome/Chromium para fidelidade ao HTML; fallback simples perde branding rico. | Configurar/validar `BETRE_PDF_BROWSER_PATH` na VPS e testar documento comercial real. |
| Alta | E2E autenticado | Specs de refresh, RichText/tabela, CSP e exclusão descartável existem, mas dependem de massa local/homologação. | Provisionar credencial Admin descartável e executar `npm run e2e` no ambiente controlado. |
| Alta | CSP browser smoke | Headers e CSP estão ativos e o smoke HTTP/asset passou pela VPS, mas faltou inspeção de console e navegação autenticada porque o navegador integrado não estava disponível. | Executar Playwright autenticado em homologação e revisar violações antes de remover `unsafe-inline`. |
| Alta | SMTP | Cadastro, recuperação, alteração de e-mail e proposta dependem de configuração externa; falta hardening/monitoramento amplo. | Smoke controlado, alertas e testes de falha/retry sem expor secrets. |
| Alta | Anexos/storage | Limites, autorização, download e falhas de storage não têm suíte integrada ampla. | Testes com storage temporário e payloads limite. |
| Média | Autoexclusão | Usuário não pode excluir a própria conta pela administração; não existe fluxo completo de solicitação + confirmação por e-mail em Configurações. | Definir política LGPD e implementar endpoint/confirm token/auditoria. |
| Média | Audit/Timeline | `LoginBlocked`, `ProposalSend`, `UserDelete` e `EmailChangeRequest` têm cobertura de metadata; falta ampliar a apresentação desses eventos nas timelines de entidades. | Criar cenários de UI/timeline e validar textos para operadores. |
| Média | LGPD | Retenção/anonimização ainda pedem E2E com massa descartável e rollback operacional. | Rodada isolada em banco de teste. |
| Média | Preferências | Timezone e parte das preferências continuam locais ao navegador. | Persistir por usuário no backend quando priorizado. |
| Média | Pricing | Pricing Templates ainda não é fonte central inequívoca; catálogo usa categorias limitadas. | Decidir integração central ou retirada da navegação; modelar categorias se necessário. |
| Média | UI | Falta visual regression mobile/dark mode e auditoria automatizada de acessibilidade. | Playwright screenshots + axe nas rotas principais. |
| Baixa | Performance | Não houve rodada dedicada de análise de bundle e budgets. | Rodar bundle analysis e definir budgets. |
| Baixa | Arquitetura | Rotas seguem centralizadas e selectors de domínio ainda são compartilhados a partir de features. | Refatorar apenas em lote pequeno e testado. |

Itens já concluídos e removidos daqui: drift `RichText`/exclusão de usuário, token persistido em `localStorage`, payload de alteração de e-mail, sanitização RichText nas duas camadas, URL hardcoded, `UserDto` opcional e lockout progressivo por identificador.
