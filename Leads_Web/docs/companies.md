# Companies

A FE-009 implementa o modulo de contas comerciais em:

```text
/app/companies
/app/companies/new
/app/companies/:id
/app/companies/:id/edit
```

## Lista

A listagem usa tabela operacional com filtros por:

- `query`
- `ownerId`
- `archived`
- `page`, `pageSize`, `sortBy`, `sortDir`

O filtro de owner usa dropdown de usuarios ativos. `Leitura` consulta companies, mas nao ve acoes de escrita.

## Detalhe

O detalhe funciona como hub da conta e usa abas:

- Resumo
- Contatos
- Oportunidades
- Timeline
- Notas
- Anexos

As abas relacionadas sao carregadas sob demanda ao serem abertas. O header destaca situacao, owner, CNPJ e ultima atualizacao.

## Operacao

`Admin` e `Comercial` podem:

- criar/editar company
- arquivar/desarquivar
- consultar duplicidades
- executar merge controlado
- criar notas internas

`Leitura` navega, consulta e acompanha historico sem acoes de escrita.

## Duplicidade e merge

O painel de duplicidades usa:

- `GET /api/v1/companies/duplicates`
- `POST /api/v1/companies/{winnerId}/merge`

A company aberta e tratada como vencedora. O candidato selecionado e o perdedor e o merge exige confirmacao.

## CompanySelect

`CompanySelect` fica em:

```text
src/app/features/companies/components/company-select
```

Ele e reutilizavel para modulos futuros como contacts, opportunities, estimates e proposals.

## Observacao tecnica

Alguns responses de Companies/Contacts chegam tipados como `void` no cliente. A feature usa um wrapper fino com `HttpClient` tipado localmente para esses endpoints.
