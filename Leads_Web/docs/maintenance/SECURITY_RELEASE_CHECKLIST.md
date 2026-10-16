# Checklist de segurança para homologação e deploy futuro

Este checklist não autoriza nem executa deploy.

## Antes de publicar

1. Confirmar que migration `CRM032_LoginLockout` e o cliente HTTP em `src/app/core/api/generated` estão versionados juntos.
2. Confirmar por nome: `FRONTEND_BASE_URL`, `LOGIN_LOCKOUT_HASH_KEY` (ou fallback `JWT_SECRET`), CORS, JWT, CAPTCHA, SMTP e `BETRE_PDF_BROWSER_PATH`.
3. Executar lint, builds Debug/Release, testes, E2E autenticado e `git diff --check`.
4. Criar backup do banco e revisar SQL da migration; não aplicar sem janela e rollback.
5. Executar `nginx -t`; em homologação, usar CSP report-only se a matriz abaixo ainda não tiver sido concluída.

## Smoke controlado

- Login inválido repetido: quinta falha retorna 429 genérico; conta correta permanece bloqueada durante a janela.
- Login válido, reload e refresh: sessão retorna e `betre.crm.accessToken` não aparece no storage.
- Dashboard/lazy chunks, logo, fontes e chamadas para a API carregam sem violação CSP crítica.
- Proposta com heading, lista e tabela salva/renderiza sem atributos ou scripts perigosos.
- PDF usa navegador configurado; validar branding e anexo em caixa SMTP de homologação.
- Criar usuário, forgot password, request access e alteração de e-mail somente com destinatários controlados.
- Excluir somente usuário descartável não Admin e confirmar `UserDelete` na auditoria.
- Confirmar `LoginBlocked`, `EmailChangeRequest` e `ProposalSend` sem senha, token ou e-mail de destinatário nos metadados.

## Pós-publicação

- Health live/ready, status do serviço, logs estruturados e ausência de loop de refresh.
- Consultar migrations aplicadas e métricas de 401/429 sem expor identificadores.
- Repetir smoke mínimo e manter plano de rollback do binário e banco.
