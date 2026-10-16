# LGPD operacional

Modulo administrativo para operacoes sensiveis de LGPD no CRM.

## Rotas

```text
/app/lgpd
/app/lgpd/anonymize
/app/lgpd/retention-policies
```

## Permissoes

- `Admin`: acessa exportacao, anonimizacao e politicas de retencao.
- `Comercial`: bloqueado por rota e menu.
- `Leitura`: bloqueado por rota e menu.

A autorizacao final continua no backend. A UI apenas reflete a politica administrativa dos
endpoints LGPD.

## Exportacao por e-mail

A rota `/app/lgpd` consulta:

```text
GET /api/v1/lgpd/data-subjects/export?email={email}
```

O resultado mostra:

- e-mail pesquisado
- estado `found` / `not found`
- resumo por entidade
- entidades retornadas agrupadas por tipo
- campos pessoais estruturados encontrados
- relacionamentos retornados pela API

Quando nenhum dado estruturado for encontrado, a tela mostra um estado vazio claro para consulta
administrativa.

## Anonimizacao

A rota `/app/lgpd/anonymize` executa:

```text
POST /api/v1/lgpd/anonymize
```

O fluxo exige:

- e-mail valido
- motivo obrigatorio
- ao menos um escopo selecionado
- aceite explicito de irreversibilidade
- digitacao de `ANONIMIZAR`
- confirmacao final em dialog sensivel

Escopos suportados pelo contrato atual:

```text
leads
contacts
activities
```

A UI nao oferece escopos que a API nao suporta. Apos a execucao, a tela mostra os contadores
retornados pelo backend e o hash do e-mail quando disponivel.

## Politicas de retencao

A rota `/app/lgpd/retention-policies` consulta:

```text
GET /api/v1/lgpd/retention-policies
```

A lista exibe entidade, tipo de dado, dias de retencao, acao, origem e estado ativo/inativo. Essa
tela e apenas consultiva nesta etapa.

## Cuidados operacionais

- Operacoes LGPD devem ser executadas somente por administradores autorizados.
- A anonimizacao deve ser preferida a exclusao fisica quando o historico comercial precisa ser
  preservado.
- Antes de anonimizar, use a exportacao para revisar onde os dados pessoais aparecem.
- A confirmacao forte existe para reduzir execucoes acidentais de uma acao sensivel.
