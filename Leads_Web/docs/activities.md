# Activities e Minha Agenda

A FE-013 implementa o modulo operacional de atividades em `/app/activities` e a agenda do usuario em `/app/activities/my-agenda`.

## Rotas

```text
/app/activities
/app/activities/my-agenda
/app/activities/new
/app/activities/:id
/app/activities/:id/edit
```

## Lista geral

- A lista usa `GET /api/v1/activities`.
- Filtros suportados: tipo, status, owner, periodo, pagina e ordenacao.
- O filtro de owner aparece para `Admin`; demais perfis seguem a visao permitida pelo backend.
- Acoes de escrita ficam restritas a `Admin` e `Comercial`.

## Minha Agenda

- A agenda usa `GET /api/v1/activities/my-agenda`.
- Filtros: `All`, `Overdue`, `Today`, `Upcoming` e `Done`.
- A visao `All` agrupa atividades por urgencia: atrasadas, hoje e proximas.
- Datas sao tratadas em UTC no contrato da API. Inputs `datetime-local` sao convertidos para ISO UTC antes do envio.

## Formulario

- Create/edit usa `POST /api/v1/activities` e `PUT /api/v1/activities/{id}`.
- Campos principais: tipo, assunto, contexto, occurredAt, dueAt, owner e vinculo comercial.
- O `EntityLinkPicker` evita pedir GUID manual e permite vincular a Lead, Company, Contact ou Opportunity.

## Detalhe

- O detalhe dedicado usa `GET /api/v1/activities/{id}`.
- Lista, agenda semanal e cards apontam para `/app/activities/:id` quando existe ID.
- A tela exibe tipo, status, vencimento, conclusao, responsavel, vinculo comercial, descricao e acoes de editar/concluir conforme permissao.

## Complete

- A acao rapida de concluir usa `POST /api/v1/activities/{id}/complete`.
- Apos concluir, a lista ou agenda e recarregada para manter o estado consistente.

## RBAC

- `Admin`: consulta, cria, edita e conclui.
- `Comercial`: consulta, cria, edita e conclui dentro das regras do backend.
- `Leitura`: consulta sem acoes de escrita.

A autorizacao final continua sempre no backend.
