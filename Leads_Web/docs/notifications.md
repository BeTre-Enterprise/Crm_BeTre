# Notifications

A FE-014 adiciona notificações internas ao CRM, consumindo os endpoints do backend:

```text
GET  /api/v1/notifications
POST /api/v1/notifications/{id}/mark-read
```

## Experiência

As notificações aparecem em dois pontos:

```text
/app/notifications
Header autenticado > Notificações
```

O header mostra um sino compacto com contador de não lidas, lista recente, horário, tipo, resumo, ação de marcar como lida e link para a central completa.

A página `/app/notifications` permite consultar todas, não lidas ou lidas, com paginação e estados de loading, erro e lista vazia.

## Atualização

A estratégia inicial é refresh manual e refresh automático após `mark-read`. Não há realtime ou push nesta etapa para manter a base simples e previsível.

## Navegação contextual

Quando a API informa `relatedEntityType` e `relatedEntityId`, a UI tenta navegar para o contexto correspondente:

```text
Lead        -> /app/leads/:id
Company     -> /app/companies/:id
Contact     -> /app/contacts/:id
Opportunity -> /app/opportunities/:id
Activity    -> /app/activities
Proposal    -> /app/proposals
Estimate    -> /app/estimates
```

Quando o destino ainda não possui detalhe dedicado, o link direciona para a lista do módulo.

## Segurança e ownership

O backend retorna apenas notificações do usuário autenticado. A UI também filtra defensivamente por `userId` quando esse campo vem no payload, evitando mistura visual entre sessões.

## Mark-read

`mark-read` pode ser executado pelo dropdown ou pela lista completa. Após sucesso, o contador e a lista são recarregados e um toast confirma a ação.
