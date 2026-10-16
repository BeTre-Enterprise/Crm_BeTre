# CRM-010 - Activities

Modulo para registrar atividades comerciais vinculadas ao CRM: ligacoes, emails, reunioes, notas e tarefas.

## Permissoes

- `Admin`, `Comercial` e `Leitura`: podem consultar.
- `Admin` e `Comercial`: podem criar, atualizar e concluir.
- `Leitura`: read-only.

## Tipos e status

Tipos aceitos:

- `Call`
- `Email`
- `Meeting`
- `Note`
- `Task`

Status:

- `Open`
- `Done`

## Endpoints

```http
GET /api/v1/activities?page=1&pageSize=20&type=Task&status=Open&ownerId={ownerUserId}&companyId={companyId}&contactId={contactId}&opportunityId={opportunityId}&leadId={leadId}&from=2026-04-01T00:00:00Z&to=2026-04-30T23:59:59Z&sortBy=dueAt&sortDir=asc
```

Filtros disponiveis:

- `type`
- `status`
- `ownerId`
- `companyId`
- `contactId`
- `opportunityId`
- `leadId`
- `from`
- `to`
- `sortBy`
- `sortDir`

```http
GET /api/v1/activities/{id}
```

```http
POST /api/v1/activities
Content-Type: application/json

{
  "type": "Task",
  "subject": "Follow up proposal",
  "body": "Call the customer to review proposal questions.",
  "occurredAt": null,
  "dueAt": "2026-05-02T13:00:00Z",
  "ownerUserId": null,
  "companyId": "00000000-0000-0000-0000-000000000000",
  "contactId": null,
  "opportunityId": null,
  "leadId": null
}
```

```http
PUT /api/v1/activities/{id}
Content-Type: application/json

{
  "type": "Meeting",
  "subject": "Discovery call",
  "body": "Initial discovery meeting notes.",
  "occurredAt": "2026-05-01T14:00:00Z",
  "dueAt": null,
  "ownerUserId": null,
  "companyId": "00000000-0000-0000-0000-000000000000",
  "contactId": "11111111-1111-1111-1111-111111111111",
  "opportunityId": "22222222-2222-2222-2222-222222222222",
  "leadId": null
}
```

```http
POST /api/v1/activities/{id}/complete
```

## Regras

- `subject` e `type` sao obrigatorios.
- Uma activity nasce com `status = Open`.
- `complete` so e permitido quando `status = Open`.
- Ao concluir, a API preenche `completedAt` em UTC e altera `status` para `Done`.
- Os vinculos com Company, Contact, Opportunity e Lead sao opcionais.
- Create, update e complete geram `AuditLog`.
