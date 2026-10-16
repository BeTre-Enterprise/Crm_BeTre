# Testes

Tudo que é teste do frontend fica em `test/`. O código da aplicação fica em `src/`.

```text
test/
  helpers/     stubs e utilitários compartilhados dos unitários
  unit/        specs Vitest (espelham a árvore de src/app)
  e2e/
    helpers/   login, API e env do Playwright
    specs/     cenários ponta a ponta
```

## Unit e smoke tests

Rodar uma vez:

```powershell
npm test -- --watch=false
```

Modo watch:

```powershell
npm test
```

Os testes usam o builder de unit tests do Angular com Vitest. Priorize testes pequenos para:

- guards;
- services;
- adapters;
- componentes shared;
- fluxos de pagina com estados importantes.

## E2E

Instalar browser:

```powershell
npm run e2e:install
```

Rodar:

```powershell
$env:E2E_EMAIL="admin@betre.local"
$env:E2E_PASSWORD="senha-do-usuario"
$env:E2E_API_URL="http://127.0.0.1:5230"
npm run e2e
```

Com browser visivel:

```powershell
npm run e2e:headed
```

Se o frontend ja estiver rodando:

```powershell
$env:E2E_SKIP_WEB_SERVER="true"
npm run e2e
```

Helpers atuais:

- `auth.ts`: login e sessao.
- `e2e-api.ts`: criacao/consulta de massa pela API real.
- `e2e-env.ts`: leitura de env vars e deteccao de credenciais.

Specs atuais:

- `auth-login.spec.ts`
- `commercial-critical-flows.spec.ts`
- `commercial-regression.spec.ts`
- `navigation-access.spec.ts`

Sem `E2E_PASSWORD`, a suite ainda valida cenarios anonimos de login/protecao de rota e pula os cenarios que dependem de backend autenticado. Com credenciais, os fluxos comerciais e a navegacao autenticada rodam contra API real.

## Dados de teste

A suite E2E cria registros reais com prefixo `E2E` e timestamp. Rode contra ambiente local descartavel ou homologacao. Nao rode E2E contra producao.

Variaveis principais:

```text
E2E_EMAIL
E2E_PASSWORD
E2E_BASE_URL
E2E_API_URL
E2E_SKIP_WEB_SERVER
```

## Evidencias

Em falhas, Playwright captura screenshot, trace e video. Artefatos:

```text
test-results/e2e
playwright-report
```

## Antes do PR

Minimo esperado:

```powershell
npm run lint
npm test -- --watch=false
npm run build
```

Rode E2E quando mexer em auth, leads, opportunities, activities, estimates ou proposals.
