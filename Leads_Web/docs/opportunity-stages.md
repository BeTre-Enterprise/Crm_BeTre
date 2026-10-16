# Opportunity stages admin

A FE-022 adiciona a gestao administrativa dos stages que controlam o pipeline board.

## Rotas

```text
/app/opportunity-stages
/app/opportunity-stages/new
/app/opportunity-stages/:id
/app/opportunity-stages/:id/edit
```

Todas as rotas exigem `pipeline-config.write` pelo `capabilityGuard` — configurar o funil e acao de administracao, nao leitura. Hoje, `Admin` e `GestorComercial` a recebem na matriz do backend.

## Fluxo

- A lista consome `GET /api/v1/opportunity-stages`.
- O detalhe consulta a lista e localiza a etapa por ID, pois o backend ainda nao expoe `GET /api/v1/opportunity-stages/{id}`.
- A UI ordena os registros por `sortOrder` para refletir a ordem do Kanban.
- Criacao usa `POST /api/v1/opportunity-stages`.
- Edicao usa `PUT /api/v1/opportunity-stages/{id}`.
- Desativacao usa `POST /api/v1/opportunity-stages/{id}/deactivate`.
- Nao ha endpoint de reativacao; etapas inativas permanecem consultaveis e podem ser editadas conforme regra do backend.

## Impacto no pipeline

Stages controlam as colunas e a ordenacao visual de `/app/opportunities/board`.
Alterar `sortOrder` muda a leitura do pipeline. Desativar um stage remove a etapa de fluxos ativos, filtros e seletores operacionais, sem apagar historico.

A tela mostra um aviso de impacto antes da lista e exige confirmacao para desativar.

## Componentes

```text
features/admin-opportunity-stages/components/opportunity-stage-form
features/admin-opportunity-stages/components/opportunity-stage-status-badge
features/admin-opportunity-stages/components/opportunity-stage-select
```

`OpportunityStageSelect` e reutilizavel em formularios futuros que precisem selecionar stages administrativos. Por padrao, ele mostra apenas stages ativos; use `activeOnly=false` quando precisar exibir historico/inativos.

## Permissoes

- `Admin`: consulta, cria, edita e desativa.
- `GestorComercial`: consulta, cria, edita e desativa conforme politica atual do frontend.
- `Comercial`: bloqueado.
- `Leitura`: bloqueado.

O backend permanece como autoridade final de autorizacao.

## Estados tratados

- loading
- lista vazia
- erro de API
- stage ativo/inativo
- erro de validacao no formulario
- erro ao desativar
