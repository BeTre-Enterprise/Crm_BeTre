# CRM-008 - Pipeline de oportunidades

Implementa o funil comercial com estagios configuraveis, oportunidades e acoes de fluxo. Todos os endpoints usam autenticacao JWT.

## Permissoes

- Leitura: pode listar stages e consultar oportunidades.
- Comercial/Admin: pode criar e alterar oportunidades, mover stage e marcar ganho/perdido.
- Admin: pode criar, editar e desativar stages.

## Opportunity stages

```http
GET /api/v1/opportunity-stages
```

```http
POST /api/v1/opportunity-stages
Content-Type: application/json

{
  "name": "Proposal",
  "sortOrder": 4,
  "isActive": true
}
```

```http
PUT /api/v1/opportunity-stages/{id}
Content-Type: application/json

{
  "name": "Negotiation",
  "sortOrder": 5,
  "isActive": true
}
```

```http
POST /api/v1/opportunity-stages/{id}/deactivate
```

## Opportunities

```http
GET /api/v1/opportunities?page=1&pageSize=20&status=Open&stageId={stageId}&companyId={companyId}&ownerId={ownerUserId}&query=alpha&sortBy=createdAt&sortDir=desc
```

Filtros disponiveis: `status`, `stageId`, `companyId`, `ownerId`, `from`, `to`, `query`, `sortBy`, `sortDir`.

```http
GET /api/v1/opportunities/{id}
```

```http
POST /api/v1/opportunities
Content-Type: application/json

{
  "title": "Enterprise CRM rollout",
  "companyId": "00000000-0000-0000-0000-000000000000",
  "primaryContactId": null,
  "ownerUserId": null,
  "stageId": "10000000-0000-0000-0000-000000000001",
  "expectedValue": 25000,
  "probability": 0.25,
  "expectedCloseDate": "2026-05-30T00:00:00Z"
}
```

```http
PUT /api/v1/opportunities/{id}
Content-Type: application/json

{
  "title": "Enterprise CRM rollout - updated",
  "companyId": "00000000-0000-0000-0000-000000000000",
  "primaryContactId": null,
  "ownerUserId": null,
  "stageId": "10000000-0000-0000-0000-000000000002",
  "expectedValue": 30000,
  "probability": 0.5,
  "expectedCloseDate": "2026-06-15T00:00:00Z"
}
```

## Acoes de fluxo

```http
POST /api/v1/opportunities/{id}/move-stage
Content-Type: application/json

{
  "stageId": "10000000-0000-0000-0000-000000000003"
}
```

```http
POST /api/v1/opportunities/{id}/mark-won
Content-Type: application/json

{
  "wonValue": 32000
}
```

```http
POST /api/v1/opportunities/{id}/mark-lost
Content-Type: application/json

{
  "reason": "No budget"
}
```

Nao e permitido mover, editar, ganhar ou perder uma oportunidade que ja esteja com status `Won` ou `Lost`. As transicoes de stage, ganho e perda geram registros em `crm.AuditLogs`.
