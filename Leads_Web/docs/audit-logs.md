# Audit Logs

Modulo de compliance para consulta operacional de eventos auditados pelo `LeadsApi`.

## Rotas

```text
/app/audit-logs
/app/audit-logs/:id
```

## Permissoes

- `Admin`: consulta lista e detalhe.
- `Leitura`: consulta lista e detalhe para apoio de auditoria.
- `Comercial`: bloqueado por rota e menu.

A autorizacao final continua no backend. A UI apenas reflete a mesma politica do endpoint
`GET /api/v1/audit-logs`.

## Filtros

A lista suporta query params:

```text
from
to
actorUserId
entityType
entityId
action
page
pageSize
sortBy
sortDir
```

Os campos aceitam os nomes usados pelo backend. `sortBy` deve usar valores suportados pela API,
como `occurredAt`, `action`, `entityType` e `actorEmail`.

## Detalhe

O backend atual expoe apenas consulta paginada. Por isso, o detalhe usa o item navegado pela lista
via navigation state. Em reload direto de `/app/audit-logs/:id`, a tela faz uma busca recente nas
primeiras paginas para recuperar o evento.

Limitacao conhecida: ainda falta `GET /api/v1/audit-logs/{id}` no backend/contrato para tornar links
antigos confiaveis. Quando o evento nao estiver na janela recente, a tela informa essa limitacao e
orienta voltar para a lista com filtros.

## Metadata JSON

O detalhe mostra:

- `metadataJson`
- `oldValuesJson`
- `newValuesJson`

Cada bloco usa `JsonViewer`, com formatacao quando o conteudo e JSON valido, estado vazio quando
nao ha metadata e colapso/expansao para reduzir ruido em payloads maiores.

## Navegacao contextual

Quando `entityType` e `entityId` permitem rota conhecida, a UI exibe link para a entidade
relacionada. Exemplos suportados:

- Lead
- Company
- Contact
- Opportunity
- Estimate
- Proposal
- User
- PricingTemplate
- ServiceCatalogItem
- LaborRole
- RateCardRate
- OpportunityStage

Tipos desconhecidos continuam consultaveis, mas sem link para evitar acoplamento fragil.
