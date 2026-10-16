# Filtering and sorting guide

Este guia resume o contrato atual dos endpoints paginados do CRM para uso pelo front.

## Padrao de paginacao

Use `page` e `pageSize` em query string:

```text
GET /api/v1/admin/leads?page=1&pageSize=20
```

Respostas paginadas seguem o shape:

```json
{
  "items": [],
  "total": 0,
  "page": 1,
  "pageSize": 20
}
```

## Padrao de ordenacao

Use:

- `sortBy`: nome do campo suportado pelo endpoint.
- `sortDir`: `asc` ou `desc`.

Quando `sortDir` nao e `asc`, os repositorios ordenam como `desc`. Quando `sortBy` nao e informado ou nao e reconhecido, o default pratico e `createdAt`.

```text
GET /api/v1/opportunities?page=1&pageSize=20&sortBy=expectedCloseDate&sortDir=asc
```

## Filtros comuns

### Leads admin

Filtros: `status`, `from`, `to`, `source`, `service`, `company`, `ownerId`, `sortBy`, `sortDir`.

```text
GET /api/v1/admin/leads?page=1&pageSize=20&status=Created&source=landing-betre&sortBy=createdAt&sortDir=desc
GET /api/v1/admin/leads?ownerId={userId}&from=2026-04-01T00:00:00Z&to=2026-04-30T23:59:59Z
```

### Opportunities

Filtros: `status`, `stageId`, `companyId`, `ownerId`, `from`, `to`, `query`, `sortBy`, `sortDir`.

```text
GET /api/v1/opportunities?page=1&pageSize=20&status=Open&stageId={stageId}&sortBy=updatedAt&sortDir=desc
GET /api/v1/opportunities?companyId={companyId}&ownerId={userId}&query=analytics
```

### Companies

Filtros: `query`, `ownerId`, `isArchived`, `sortBy`, `sortDir`.

```text
GET /api/v1/companies?page=1&pageSize=20&query=betre&isArchived=false&sortBy=name&sortDir=asc
```

### Contacts

Filtros: `query`, `companyId`, `ownerId`, `sortBy`, `sortDir`.

```text
GET /api/v1/contacts?companyId={companyId}&query=maria&sortBy=isPrimary&sortDir=desc
```

### Activities

Filtros: `type`, `status`, `ownerId`, `companyId`, `contactId`, `opportunityId`, `leadId`, `from`, `to`, `sortBy`, `sortDir`.

```text
GET /api/v1/activities?status=Open&ownerId={userId}&sortBy=dueAt&sortDir=asc
```

### Estimates e proposals

Filtros por oportunidade e status:

```text
GET /api/v1/estimates?opportunityId={opportunityId}&status=Draft&sortBy=version&sortDir=desc
GET /api/v1/proposals?opportunityId={opportunityId}&status=Sent&sortBy=validUntil&sortDir=asc
```

### CRM overview e my-work

Os endpoints de dashboard retornam agregacoes, portanto nao usam `page`, `pageSize`, `sortBy` ou `sortDir`.

Filtros:

- `from`: inicio do periodo em UTC.
- `to`: fim do periodo em UTC.
- `ownerId`: filtra metricas por responsavel quando aplicavel.

```text
GET /api/v1/crm/overview?from=2026-04-01T00:00:00Z&to=2026-04-30T23:59:59Z
GET /api/v1/crm/overview?ownerId={userId}&from=2026-04-01T00:00:00Z&to=2026-04-30T23:59:59Z
GET /api/v1/crm/my-work
GET /api/v1/crm/my-work?from=2026-04-01T00:00:00Z&to=2026-04-30T23:59:59Z
```

Em `my-work`, o usuario autenticado e usado como responsavel padrao. Apenas `Admin` pode consultar outro `ownerId`.

## Autenticacao

Endpoints de CRM exigem JWT Bearer:

```text
Authorization: Bearer {accessToken}
```

Obtenha o token em:

```text
POST /api/v1/auth/login
```
