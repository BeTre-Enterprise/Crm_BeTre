# Service Catalog

O modulo de Service Catalog centraliza itens comerciais reutilizaveis da BeTre para propostas e ofertas recorrentes.

## Rotas

- `/app/service-catalog`: listagem com filtros.
- `/app/service-catalog/new`: criacao, apenas `Admin` e `Comercial`.
- `/app/service-catalog/:id`: detalhe.
- `/app/service-catalog/:id/edit`: edicao, apenas `Admin` e `Comercial`.

## Filtros

A listagem usa query params para manter a navegacao reproduzivel:

- `query`: busca por codigo, nome, descricao ou tags.
- `category`: `Software`, `DataBI` ou `Automation`.
- `isActive`: `true` ou `false`.
- `page` e `pageSize`: paginacao.

## Campos

O formulario reflete o contrato atual da API:

- codigo
- nome
- categoria
- unidade padrao
- descricao
- tags

Nao ha preco no contrato atual de Service Catalog. Valores comerciais continuam em estimates/proposals e pricing templates.

## Ativo e inativo

Itens inativos permanecem historicos, mas devem deixar de ser usados como opcao padrao em novos proposal items.
O `ServiceCatalogItemSelect` carrega apenas itens ativos por padrao.

## Permissoes

- `Admin`, `Comercial`, `Leitura`: consultam.
- `Admin`, `Comercial`: criam, editam e desativam.
- `Leitura`: nao visualiza acoes de escrita.

## Reuso

`ServiceCatalogItemSelect` deve ser usado em formulários comerciais futuros, especialmente proposal items, para evitar IDs manuais e preservar consistencia operacional.
