# CRM-011 - Service Catalog

Modulo para centralizar os servicos vendaveis da BeTre e reutilizar em estimativas e propostas.

## Modelo

Tabela: `crm.ServiceCatalogItems`

- `Id`
- `Code` unico e normalizado em uppercase
- `Name`
- `Category`: `Software`, `DataBI`, `Automation`
- `Description`
- `DefaultUnit`: `Hour`, `Fixed`
- `IsActive`
- `Tags` em CSV
- `CreatedAt`, `UpdatedAt`

## Endpoints

Todos exigem JWT.

Leitura: `Admin`, `Comercial`, `Leitura`.

Escrita: `Admin`, `Comercial`.

### Listar

`GET /api/v1/service-catalog?page&pageSize&query&category&isActive&sortBy&sortDir`

Filtros:

- `query`: busca em `Code`, `Name`, `Description`, `Tags`
- `category`: `Software`, `DataBI`, `Automation`
- `isActive`: `true` ou `false`

Ordenacao:

- `createdAt`
- `updatedAt`
- `code`
- `name`
- `category`
- `defaultUnit`
- `isActive`

### Obter por ID

`GET /api/v1/service-catalog/{id}`

### Criar

`POST /api/v1/service-catalog`

```json
{
  "code": "DEV-SPRINT",
  "name": "Development Sprint",
  "category": "Software",
  "description": ".NET delivery sprint",
  "defaultUnit": "Hour",
  "tags": "dotnet,backend,api"
}
```

### Atualizar

`PUT /api/v1/service-catalog/{id}`

Usa o mesmo payload de criacao.

### Inativar

`POST /api/v1/service-catalog/{id}/deactivate`

Nao remove o registro. Apenas define `IsActive = false`.

## Auditoria

Gerada para:

- `ServiceCatalogCreate`
- `ServiceCatalogUpdate`
- `ServiceCatalogDeactivate`
