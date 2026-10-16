# Dedupe e merge reutilizavel

Padrao de UI para consulta de duplicidade e merge em entidades comerciais.

## Entidades suportadas

```text
Lead
Company
Contact
```

## Onde e usado

- Detalhe de lead
- Detalhe de company
- Detalhe de contact

Cada tela continua usando o service do proprio dominio para consultar duplicados e executar merge,
mas a experiencia visual fica centralizada em `src/app/shared/dedupe`.

## Componentes shared

```text
DuplicateCandidatesList
MergeComparePanel
MergeConfirmDialog
```

`DuplicateCandidatesList` mostra candidatos, score, campos comparaveis e estado sem duplicados.
`MergeComparePanel` compara o registro vencedor com o duplicado que sera consolidado.
`MergeConfirmDialog` exige confirmacao textual `MERGE` antes de executar a operacao.

## Estrategia padrao

`DedupeMergeService` monta o payload padrao:

```text
name  -> preferNonEmpty
email -> preferNonEmpty
phone -> preferNonEmpty
```

O registro aberto na tela e sempre o `winner`. O candidato selecionado e enviado como `loserId`.

## Permissoes

- `Admin`: consulta duplicados e executa merge.
- `Comercial`: consulta duplicados e executa merge.
- `Leitura`: consulta duplicados quando o backend permitir, mas nao ve acao de merge.

A autorizacao final continua no backend. A UI apenas evita acao sensivel para perfis sem escrita.

## Cuidados operacionais

- Merge e uma operacao sensivel e transacional.
- O usuario deve revisar winner e loser antes de confirmar.
- Conflitos, permissao insuficiente ou estado invalido retornam feedback claro no detalhe da
  entidade.
- O fluxo usa confirmacao obrigatoria para reduzir merges acidentais.
