# Testes E2E

## Objetivo

A suíte E2E cobre os fluxos comerciais do CRM com Playwright, usando o frontend real contra a
API real — sem mocks de rede nos fluxos de negócio. A massa é criada por API antes de cada
cenário, e a verificação acontece na interface.

## O gate crítico

Um subconjunto dos cenários é marcado com a tag `@critical`: são os fluxos que, quebrados,
tornam o CRM inutilizável — entrar, navegar pelas áreas, converter um lead, mover uma
oportunidade, concluir uma atividade, aceitar uma proposta, e as duas verificações de
segurança (sanitização de RichText e exclusão de usuário).

```bash
npm run e2e:critical
```

`E2E_REQUIRED=true` transforma cenário pulado em falha. Sem isso, uma execução sem
credencial "passa" pulando tudo — útil na máquina de quem não subiu o backend, mas enganoso
quando a intenção é validar cobertura real. É o mesmo mecanismo que
`MIGRATION_TESTS_REQUIRED` na API.

## Auditoria de acessibilidade

`test/e2e/specs/accessibility.spec.ts` roda o axe-core contra os fluxos prioritários e cobre, por teclado, a
paleta de comandos e as colunas do funil:

```bash
npm run e2e:a11y
```

O que ele encontra, o que foi corrigido e o que ficou como exceção está em
`docs/accessibility.md`.

## Requisitos

- SQL Server acessível.
- Backend `LeadsApi` no ar.
- Frontend `LeadsWeb` no ar (ou iniciado pelo próprio Playwright).
- Um usuário `Admin` para os fluxos comerciais e administrativos.
- Browser do Playwright instalado: `npm run e2e:install`.

## Rodando localmente, do zero

### 1. SQL Server

```bash
docker run -d --name mssql-dev -p 11433:1433 \
  -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=Dev!Local123' -e MSSQL_PID=Developer \
  mcr.microsoft.com/mssql/server:2022-latest
```

### 2. Backend

No repositório `Leads_API`, com o banco dedicado ao E2E — nunca o banco de trabalho:

```bash
ConnectionStrings__Default='Server=127.0.0.1,11433;Database=LeadsE2E;User Id=sa;Password=Dev!Local123;TrustServerCertificate=True' \
JWT_SECRET=dev-secret-dev-secret-dev-secret-1234567890 \
CAPTCHA_BYPASS=true \
ASPNETCORE_URLS='http://localhost:5230' \
ASPNETCORE_ENVIRONMENT=Development \
SEED_ADMIN_EMAIL=admin@betre.local \
SEED_ADMIN_PASSWORD='E2e!Local123' \
dotnet run --project src/BeTre.Leads.Web
```

As migrations sobem o schema sozinhas. Nada aqui toca banco de produção.

### 3. Cenários

O Playwright sobe o frontend por conta própria:

```bash
E2E_EMAIL=admin@betre.local E2E_PASSWORD='E2e!Local123' npm run e2e:critical
```

Se o frontend já estiver rodando em outra sessão, acrescente `E2E_SKIP_WEB_SERVER=true`.

Com navegador visível: `npm run e2e:headed`. A suíte inteira: `npm run e2e`.

## Duas armadilhas de ambiente

Ambas custaram diagnóstico porque o sintoma aparece longe da causa.

### O host precisa ser o mesmo

O build de desenvolvimento chama `http://localhost:5230`, e o cookie de refresh é
`SameSite=Lax`. Servindo a página em `127.0.0.1`, a chamada de refresh vira requisição entre
sites diferentes — `localhost` e `127.0.0.1` não são o mesmo site — e o navegador retém o
cookie, corretamente. A sessão morre a cada recarga e parece defeito de autenticação. Por
isso os padrões são `localhost` dos dois lados. Em produção web e API são subdomínios do
mesmo site, e o `Lax` cobre o refresh.

### Login é limitado, e a suíte respeita o limite

`POST /auth/login` aceita 5 tentativas por IP a cada 5 minutos. Com cada cenário abrindo a
própria sessão, a suíte batia no próprio limite de força bruta e o 429 chegava disfarçado de
"elemento não encontrado" em telas que nunca carregaram. O `globalSetup` autentica **uma vez
por execução** e deixa a sessão em `test-results/.auth/session.json`, que os workers
reaproveitam; só o cenário de login usa a tela de login.

O limite não se afrouxa para caber teste. Se você reexecutar a suíte várias vezes em poucos
minutos, o `globalSetup` vai falhar com 429 — espere a janela virar.

## Variáveis de ambiente

| Variável              | Padrão                  | Para quê                                                                                          |
| --------------------- | ----------------------- | ------------------------------------------------------------------------------------------------- |
| `E2E_PASSWORD`        | —                       | Obrigatória. Sem ela os cenários autenticados se pulam.                                           |
| `E2E_EMAIL`           | `admin@betre.local`     | Usuário dos cenários autenticados.                                                                |
| `E2E_BASE_URL`        | `http://localhost:4200` | Onde o frontend responde.                                                                         |
| `E2E_API_URL`         | `http://localhost:5230` | Onde a API responde.                                                                              |
| `E2E_REQUIRED`        | —                       | `true` faz pulo virar falha (use em gate obrigatório).                                            |
| `E2E_SKIP_WEB_SERVER` | —                       | `true` quando o frontend já está no ar.                                                           |
| `E2E_CHROMIUM_PATH`   | —                       | Caminho de um Chromium já instalado, quando o browser embutido do Playwright não está disponível. |

## Evidências em falha

Screenshot, trace e vídeo são capturados apenas em falha, em `test-results/e2e`; o relatório
HTML fica em `playwright-report`.

Para abrir um trace:

```bash
npx playwright show-trace test-results/e2e/<cenário>/trace.zip
```

## Dados de teste

Os cenários criam registros com prefixo `E2E` e timestamp, e exercitam escrita real. Use um
ambiente descartável — nunca produção.

## Escrevendo cenários

Prefira seletores por papel e nome acessível; `data-testid` fica para controle sem nome
acessível estável. Duas lições que a suíte já pagou:

- **Classe CSS não é contrato.** Um cenário verificava `.proposal-status`, que deixou de
  existir quando o estado virou um selo do Design System. O cenário só falhava no fim, depois
  de já ter enviado a proposta.
- **Escopo antes de nome.** `getByRole('navigation')` casa o menu lateral **e** o rastro de
  localização no cabeçalho, e `getByLabel` casa por trecho, inclusive `aria-label` — "Senha"
  achava o campo e o botão de mostrar a senha. Ancore no landmark certo e use `exact` quando
  o nome for prefixo de outro.
