# Opportunities

A FE-011 adiciona o modulo operacional de oportunidades em `/app/opportunities`.

## Rotas

```text
/app/opportunities
/app/opportunities/board
/app/opportunities/new
/app/opportunities/:id
/app/opportunities/:id/edit
```

## Fluxo

- A lista permite filtrar por texto, status, stage, company, owner e periodo.
- Os filtros ficam refletidos em query params para permitir links compartilhaveis e retorno previsivel.
- O filtro de owner aparece apenas para `Admin`; usuarios de operacao seguem sua visao normal conforme backend.
- Criar e editar oportunidade usa seletores para company, contato principal, stage e owner, sem exigir GUID manual.
- O detalhe funciona como hub comercial da oportunidade, destacando company, contato principal, owner, valor esperado, probabilidade, data esperada de fechamento, status e stage atual.
- Acoes comerciais ficam contextuais: somente oportunidades `Open` exibem mover stage, marcar ganha e marcar perdida.
- `mark-lost` exige motivo antes de enviar a acao ao backend.
- `move-stage` permite registrar motivo opcional e bloqueia selecionar o mesmo stage atual.
- O historico de stage aparece em ordem decrescente, do evento mais recente para o mais antigo.

## Pipeline board

A rota `/app/opportunities/board` apresenta o pipeline em formato kanban operacional, usando o contrato pronto do backend em `GET /api/v1/opportunities/board`.

- Cada coluna representa um stage ativo retornado pela API.
- O topo da coluna exibe quantidade de oportunidades, valor esperado total e probabilidade media.
- Os cards mostram titulo, company, valor esperado, probabilidade, data prevista de fechamento e owner quando disponivel.
- Colunas vazias exibem um estado discreto para deixar claro que nao ha oportunidades naquele stage.
- O board tambem mostra um resumo geral com quantidade total, valor esperado total e probabilidade media ponderada pela quantidade de cards.

### Movimentacao

- `Admin` e `Comercial` podem mover oportunidades pelo botao `Mover` no card.
- A movimentacao abre um dialog explicito com selecao do novo stage e motivo opcional.
- A UI bloqueia a selecao do mesmo stage atual e delega as regras finais para o backend.
- Apos sucesso, o board e recarregado de forma controlada para evitar divergencia visual.
- `Leitura` visualiza o board, mas nao ve a acao de movimentacao.

## Componentes reutilizaveis

```text
src/app/features/opportunities/components/opportunity-select
src/app/features/opportunities/components/opportunity-status-badge
src/app/features/opportunities/components/opportunity-stage-badge
src/app/features/opportunities/components/opportunity-stage-select
src/app/features/opportunities/components/stage-history
src/app/features/opportunities/components/kanban-board
src/app/features/opportunities/components/kanban-column
src/app/features/opportunities/components/opportunity-board-card
```

`OpportunitySelect` deve ser usado por proposals, activities e outros formularios que precisem vincular oportunidade. `OpportunityStageSelect` centraliza a selecao de stages ativos.

## Fechamento

- `mark-won` pode receber valor final opcional e sincroniza a oportunidade com o backend.
- `mark-lost` sempre exige motivo comercial.
- Regras invalidas, conflitos e permissoes continuam sendo validados pelo backend; a UI apenas reduz erro operacional escondendo acoes indevidas e exibindo feedback padronizado.

## RBAC

- `Admin`: consulta, cria, edita, move stage, marca ganha e marca perdida.
- `Comercial`: consulta, cria, edita, move stage, marca ganha e marca perdida.
- `Leitura`: consulta lista, detalhe, historico e board sem acoes de escrita.

A autorizacao final continua sempre no backend.
