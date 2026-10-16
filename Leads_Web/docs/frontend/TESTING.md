# Testes frontend

Atualizado em: 2026-06-19

## Comandos

```powershell
npm.cmd run lint
npm.cmd run build
npm.cmd test -- --watch=false
npm.cmd run e2e
git diff --check
```

E2E autenticado usa variáveis `E2E_EMAIL`, `E2E_PASSWORD`, `E2E_API_URL` e `E2E_BASE_URL`; nunca registrar valores.

## Estado conhecido

- Build de produção passou na rodada publicada de 2026-06-18.
- Suite frontend: 307 testes passaram nesta fase.
- Specs autenticadas cobrem restauração por refresh sem token persistido, RichText/tabela sanitizados, CSP no console e exclusão de usuário descartável. Sem `E2E_PASSWORD`, os cenários autenticados ficam explicitamente skipped.

## Cobertura prioritária

1. Proposta: criar/editar RichText e tabela, salvar, renderizar detalhe/PDF e enviar anexo.
2. Usuários: criar com SMTP, regras de exclusão e redirecionamento.
3. Mobile: filtros, tabelas reduzidas, calendário, pipeline e popovers.
4. Tutoriais: primeiro acesso, fechamento/reabertura e spotlight.
5. LGPD, anexos, auditoria/timeline e ações destrutivas.
6. Regressão visual dark/mobile e acessibilidade.

Preferir `data-testid`/`data-tour` estáveis e massa descartável com teardown.
