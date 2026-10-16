# Arquitetura do frontend

## Objetivo

O `LeadsWeb` e um CRM operacional Angular standalone. A arquitetura prioriza features lazy-loaded, integracao tipada via cliente HTTP, estado local simples e componentes shared reaproveitaveis.

## Pastas principais

```text
src/app/
  core/
  shared/
  features/
  layouts/
```

### `core`

Use para infraestrutura singleton e transversal:

- `api`: cliente HTTP, configuracao e wrappers base.
- `auth`: sessao, token storage, permissoes e helpers.
- `guards`: `authGuard`, `capabilityGuard` e protecoes de rota.
- `interceptors`: bearer token, erros HTTP e sessao expirada.
- `errors`: normalizacao de erro da API e `FormErrorMapper`.
- `navigation`: menu declarativo do app shell.
- `services`: toasts e servicos globais.
- `users`: lookup compartilhado de usuarios para dropdowns.

Nao coloque regra visual de feature em `core`.

### `shared`

Use para codigo reutilizavel e sem dependencia de dominio especifico:

- `ui`: componentes de apresentacao.
- `pipes`: formatacao de dinheiro, data/hora e status.
- `directives`: permissao visual e comportamentos compartilhados.
- `utils`: query params e helpers puros.
- `entity-context`: timeline, notes e attachments por entidade.
- `dedupe`: fluxo reutilizavel de duplicidade e merge.

Um componente vai para `shared` quando pelo menos duas features precisam dele ou quando ele representa um padrao de produto. Caso contrario, mantenha dentro da feature.

### `features`

Use para modulos de negocio e telas lazy-loaded. Cada feature deve concentrar:

```text
pages/
components/
services/
models/
```

Padrao esperado:

- Pages fazem orquestracao de rota, query params e chamadas.
- Components cuidam de visual e inputs/outputs.
- Services encapsulam chamadas ao cliente HTTP e adapters leves.
- Models guardam view models ou tipos auxiliares da feature.

### `layouts`

Use para shells e estruturas de pagina. Hoje o layout autenticado principal fica em:

```text
src/app/layouts/app-layout
```

Rotas autenticadas vivem sob `/app` e usam esse shell.

## Roteamento

- Rotas publicas ficam fora de `/app`, como `/login` e `/public/lead-test`.
- `/public/lead-test` e helper tecnico de QA/integracao do endpoint publico, nao landing publica final.
- Rotas autenticadas ficam em `/app`.
- Features devem ser lazy-loaded com `loadChildren`.
- Areas restritas usam `authGuard` + `capabilityGuard` com `data.capabilities`.

Exemplo:

```ts
{
  path: 'users',
  canActivate: [authGuard, capabilityGuard],
  data: { capabilities: ['users.read'] as Capability[] },
  loadChildren: () => import('@features/admin-users/admin-users.routes')
    .then((m) => m.ADMIN_USERS_ROUTES),
}
```

## Estado

O projeto evita state management global pesado. Use:

- estado local em pages/components para telas;
- services por feature para integracao;
- query params para filtros e pagina;
- `AuthService` para sessao e permissoes globais.

## Imports

Preferir aliases:

```text
@core/*
@shared/*
@features/*
@layouts/*
@env/*
```

Evite imports relativos longos entre features. Uma feature nao deve depender de componente interno de outra feature, exceto quando o componente foi criado explicitamente para reuso e exportado de forma clara.

## Regras praticas

- Nao edite codigo gerado em `src/app/core/api/generated`.
- Nao chame HTTP manualmente em componentes se houver service/wrapper.
- Nao duplique tabela, filtros, dialogs ou badges quando existir shared equivalente.
- Nao coloque regra de permissao apenas no template; backend continua sendo fonte final.
- Nao crie telas de marketing neste app.

## Services com filtros

- Services que chamam endpoints manuais com query string devem usar `toHttpParams` em `src/app/core/http/to-http-params.ts`.
- O helper preserva `0` e `false`, ignora `null`, `undefined` e string vazia, serializa `Date` como ISO e repete chaves para arrays.
- Evite recriar `new HttpParams()` por feature quando o comportamento esperado for o filtro padrao.

## Componentizacao incremental

- Componentes grandes devem ser reduzidos por extracoes pequenas e testaveis, preservando rotas, query params e payloads.
- Em atividades, regras de data ficam em `features/activities/utils/activity-date.utils.ts` e o resumo visual fica em `activity-status-summary`.
- Selectors de negocio como `CompanySelect`, `ContactSelect` e `OpportunitySelect` ainda vivem nas features de origem. Eles sao compartilhados na pratica, mas mover para `shared/business` deve ocorrer em lote dedicado para evitar churn amplo de imports.

## Texto e estados de UI

- Textos visiveis devem ficar em PT-BR, com acentos, evitando labels hibridas como `Owner`, `Company`, `Stage`, `Labor Role` e `Proposals`.
- `Owner` aparece para o usuario como `Responsavel`; `Company` como `Empresa`; `Stage` como `Etapa`; `Labor Role` como `Perfil de trabalho`.
- Acoes seguem verbos consistentes: `Salvar`, `Cancelar`, `Editar`, `Excluir`, `Desativar`, `Concluir`, `Voltar`, `Limpar filtros`, `Tentar novamente`.
- Loading, erro e vazio devem reutilizar `LoadingState`, `ErrorState`, `EmptyState` ou `DataTableShell` quando aplicavel.
- Enums tecnicos nao devem aparecer crus em telas operacionais; use mappers locais ou badges compartilhados.
