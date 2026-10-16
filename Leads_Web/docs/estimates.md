# Estimates com pricing comercial

O módulo de estimates fica em `/app/estimates` e permite consultar, criar, editar drafts, aprovar e clonar estimativas comerciais vinculadas a opportunities.

## Fluxo

- A criação acontece a partir de uma opportunity em `/app/estimates/new?opportunityId={id}`.
- Enquanto a estimate está em `Draft`, usuários `Admin` e `Comercial` podem editar linhas, premissas, itens fora de escopo e inputs comerciais.
- Após `Approve`, a estimate passa a preservar o snapshot comercial e deixa de ser editável.
- `Clone` cria um novo draft a partir de uma estimate existente.

## Pricing summary

A UI exibe `TotalCost`, `GrossPrice`, `MarkupPercent`, `DiscountAmount`, `AdjustmentAmount` e `FinalPrice`.

O cálculo final é sempre retornado pelo backend. O frontend apenas envia inputs e renderiza o snapshot recebido da API.

## Linhas, assumptions e out of scope

- Linhas usam `laborRoleId`, descrição e horas.
- O rate snapshot é resolvido pelo backend usando o Rate Card vigente.
- Assumptions e out of scope são listas simples para leitura comercial do escopo.

## Concorrência

Quando a API retorna conflito de `rowVersion`, o formulário exibe erro compreensível e orienta o usuário a recarregar antes de salvar novamente.

## Permissões

- `Admin` e `Comercial`: criam, editam draft, aprovam e clonam.
- `Leitura`: consulta lista e detalhe, sem ações de escrita.
