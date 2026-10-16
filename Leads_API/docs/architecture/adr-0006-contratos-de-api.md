# ADR-0006 — Contratos HTTP e cliente do frontend

- **Status:** Aceita (atualizada: contrato via HTTP tipado no frontend, sem YAML versionado)
- **Epic:** E01 (define), todas as Epics com superfície de API
- **Issue:** Leads_API#16 (detalhado em Leads_API#19 e Leads_Web#1)

> O detalhamento operacional desta ADR — shapes, tabela de status codes, normalização de
> paginação, concorrência e gates — vive em [`docs/api-standards.md`](../api-standards.md).

## Contexto

O acoplamento entre `Leads_API` e `Leads_Web` é a superfície HTTP real dos controllers.
O frontend consome essa superfície por serviços tipados em
`Leads_Web/src/app/core/api/generated`.

## Decisão

### 1. O código é a fonte; o frontend chama a API HTTP

```
Controllers + DTOs  ──(Swashbuckle)──►  /swagger (documentação opcional)
        │
        ▼
Leads_Web/src/app/core/api/generated   (chamadas HTTP tipadas)
```

Regras:

- Endpoint novo ou alterado atualiza o serviço/modelo no frontend no mesmo ciclo.
- Não há YAML de contrato versionado, gate de drift nem regeneração automática de cliente.

### 2. Convenções REST

- Rotas versionadas por prefixo: `/api/v1/<recurso-plural-kebab-case>`.
- Sub-recursos aninhados: `/api/v1/opportunities/{id}/stakeholders`.
- Comandos de lifecycle são sub-recursos verbais em `POST`, não `PATCH` com campo mágico:
  `POST /api/v1/leads/{id}/convert`, `POST /api/v1/proposals/{id}/send`.
- `GET` é sempre seguro e sem efeito colateral (nem "marcar como visto").
- JSON camelCase nos dois sentidos; datas em UTC ISO-8601.

### 3. Status codes com semântica fixa

| Código | Significado exato | Origem típica |
| --- | --- | --- |
| `200` | Operação concluída, corpo devolvido — inclui repetição idempotente | serviço |
| `201` | Recurso criado; `Location` aponta para ele | serviço |
| `204` | Concluída sem corpo (delete/ações sem retorno) | serviço |
| `400` | Entrada malformada ou regra de domínio violada | `ValidationException`, `DomainException` |
| `401` | Não autenticado / token inválido / captcha inválido | pipeline de auth |
| `403` | Autenticado, sem permissão para **este** recurso | `UnauthorizedAccessException` |
| `404` | Recurso inexistente **ou** fora do escopo de visibilidade do usuário | serviço |
| `409` | Conflito de estado ou de concorrência | `ConflictException` |
| `422` | Entrada sintaticamente válida, semanticamente rejeitada por regra de negócio de um fluxo composto | Issues que o exigirem |

### 4. Erro

Corpo de erro estável: `ApiError` com `code`, `message` e detalhes opcionais. O frontend
trata por `code`, não por texto de `message`.

### 5. Concorrência

Edições com `rowVersion` no DTO. Conflito → `409` + `code = "concurrency_conflict"`.

### 6. Evolução de DTO

- Campo novo opcional/nullable: compatível.
- Campo removido ou renomeado: breaking; exige ajuste coordenado no frontend.
- Endpoint antigo: preferir rota nova e desligar a antiga depois da migração.

### 7. Gates

| Gate | Comando |
| --- | --- |
| Build | `dotnet build LeadsApi.sln -c Release` |
| Testes | `dotnet test tests/BeTre.Leads.Tests -c Release` |

## Consequências

- **Positivas:** menos acoplamento a YAML e gerador; o frontend evolui pelas chamadas HTTP.
- **Custo aceito:** drift de shape precisa ser visto em typecheck/testes do frontend.
- **Risco controlado:** Swagger em runtime ainda documenta a API para inspeção manual.
