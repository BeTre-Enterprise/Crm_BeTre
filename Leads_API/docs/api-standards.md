# API Standards — Crm_BeTre API

Padrão operacional dos contratos HTTP da API. A decisão arquitetural correspondente está em
[`docs/architecture/adr-0006-contratos-de-api.md`](architecture/adr-0006-contratos-de-api.md);
este documento é o "como fazer" do dia a dia.

Vale para **toda** operação nova. Divergir dele exige justificativa no PR.

---

## 1) Correlação — `X-Request-Id`

- O cliente **pode enviar** o header `X-Request-Id`.
- Se não enviar, a API **gera um GUID**.
- A API **sempre devolve** o mesmo `X-Request-Id` no response.
- Logs (Serilog) carregam `XRequestId` e `TraceId`.

> Implementação: `RequestContextMiddleware`

---

## 2) Shape padrão de erro — `ApiError`

**A API tem um único formato de erro.** Não existe `ProblemDetails` em nenhuma resposta.

```json
{
  "status": 409,
  "message": "Registro alterado por outro processo.",
  "code": "concurrency_conflict",
  "propertyName": null,
  "requestId": "d48d3a62-1d9e-4d3b-8f6c-79bdcab3e3f6",
  "traceId": "0HMSR2F10K9CJ:00000001",
  "errors": null
}
```

| Campo | Significado |
| --- | --- |
| `status` | HTTP status code, repetido no corpo |
| `message` | Texto para o consumidor. **Pode mudar** — não ramifique lógica nele |
| `code` | Identificador semântico estável em `snake_case`. **É** o que o frontend usa para decidir comportamento |
| `propertyName` | Campo relacionado, quando o erro é de um campo específico |
| `requestId` / `traceId` | Correlação com o log |
| `errors[]` | Lista `{ field, error }` — presente em erro de validação |

### De onde vem cada erro

| Origem | Status | `code` |
| --- | --- | --- |
| `FluentValidation.ValidationException` | 400 | `validation_error` (+ `errors[]`) |
| `DomainException` | 400 | `DomainErrorCode` da própria exceção |
| `ConflictException` | 409 | o código passado na exceção |
| `CaptchaValidationException` | 401 | `captcha_invalid` |
| `UnauthorizedAccessException` | 401 ou 403 | `auth_error` |
| Resultado sem corpo (`NotFound()`, `Forbid()`, …) | o do resultado | `not_found`, `forbidden`, `unauthorized`, … |
| Não tratado | 500 | `internal_error` |

> Implementação: `ExceptionHandlingMiddleware` (exceções) + `UseStatusCodePages` (resultados sem corpo)
> + `InvalidModelStateResponseFilter` (ModelState).

**`SuppressMapClientErrors = true`** está ligado em `ConfigureApiBehaviorOptions`. Sem isso,
`[ApiController]` converteria `NotFound()`/`Unauthorized()` em `ProblemDetails`, e a API
passaria a ter dois formatos de erro — divergindo do contrato versionado, que documenta
`ApiError` para todos eles.

**Nenhum controller monta objeto de erro próprio** além de instanciar `ApiError` quando
precisa de um `code` específico. Nunca retorne string crua em `BadRequest`.

---

## 3) Status codes — semântica fixa

| Código | Quando | Exemplo |
| --- | --- | --- |
| `200` | Concluída com corpo — **inclui repetição idempotente** | Converter um lead já convertido devolve a mesma oportunidade |
| `201` | Recurso criado; `Location` aponta para ele | `POST /api/v1/companies` |
| `204` | Concluída sem corpo | Marcar notificação como lida |
| `400` | Entrada malformada **ou** regra de domínio violada | `name` vazio; valor negativo |
| `401` | Não autenticado, token inválido/expirado, captcha inválido | — |
| `403` | Autenticado, sem permissão para **este** recurso | Perfil `Leitura` tentando criar empresa |
| `404` | Recurso inexistente **ou** fora do escopo de visibilidade | — |
| `409` | Conflito de **estado** ou de **concorrência** | `rowVersion` divergente; proposta que não está em draft |
| `429` | Rate limit | Formulário público |
| `500` | Falha não tratada | — |

### Distinções que importam

- **403 vs 404** — se revelar a existência do recurso já é vazamento, responda `404`. Se a
  existência é pública para usuários autenticados e só a ação é restrita, `403`.
- **400 vs 409** — entrada errada é `400`; entrada correta contra um estado incompatível é
  `409`, com `code` semântico (`lead_already_converted`, `proposal_not_draft`).
- **409 vs 412** — usamos `409` para conflito de `rowVersion` enviado no corpo. `412` fica
  reservado a `If-Match`/ETag, que **não** é o mecanismo adotado.
- **400 vs 422** — o padrão é `400`. `422` só entra quando um fluxo precisa distinguir
  "payload inválido" de "payload válido, operação não permitida agora" **e** essa distinção
  muda o comportamento do frontend. Introduzir `422` exige justificativa na Issue.

---

## 4) Paginação, filtro e ordenação

### Contrato

```jsonc
// request (query string)
{ "page": 1, "pageSize": 20, "sortBy": "createdAt", "sortDir": "desc" }

// response
{ "items": [], "total": 0, "page": 1, "pageSize": 20 }
```

### Normalização

**Um único ponto**: `Pagination.Normalize(page, pageSize)`
(`BeTre.Leads.Application.Common.Contracts`).

- `page <= 0` → `1`
- `pageSize <= 0` ou `> Pagination.MaxPageSize` (100) → `Pagination.DefaultPageSize` (20)

Valores fora da faixa são **corrigidos, não rejeitados**: paginação é conveniência de
leitura, e o teto continua sendo imposto pelo servidor.

Nenhum repositório reimplementa esse clamp. O teste
`Paginacao_aplica_o_mesmo_teto_em_todos_os_endpoints` cobre os endpoints de listagem para
que a regra não divirja por módulo.

### Ordenação

`sortDir` é `asc` ou `desc`. `sortBy` aceita apenas os campos declarados pelo endpoint — a
lista permitida é validada, **nunca** interpolada em SQL.

Não crie um shape alternativo de coleção (`data`/`meta`, cursor) sem uma ADR nova.

---

## 5) Concorrência otimista

Agregados editáveis por formulário expõem `rowVersion` (base64) no DTO de leitura e o
aceitam no DTO de escrita. Hoje: `Company`, `Contact`, `Opportunity`, `Estimate`,
`Proposal`.

Fluxo:

1. o cliente devolve o `rowVersion` que recebeu;
2. o serviço valida com `ConcurrencyGuard.EnsureMatches` **antes** de aplicar mudanças;
3. divergência → `ConflictException` → **409** com `code = "concurrency_conflict"`;
4. o frontend oferece recarregar/reconciliar, **nunca** sobrescreve em silêncio.

`rowVersion` ausente ou vazio é tratado como cliente legado e não bloqueia a escrita.
Endurecer isso é decisão de janela de compatibilidade, por Issue — nunca silenciosa.

Para reordenações e operações em lote, a versão validada é a do **agregado raiz**, não a de
cada filho.

> Cobertura: cenários de 409 por agregado em `ApiStandardsTests`; comportamento com
> `rowversion` real (que o provider in-memory não gera) em
> `Concurrency/OptimisticConcurrencyTests`, contra SQL Server.

---

## 6) Idempotência de operações de lifecycle

Operações irreversíveis ou com efeito externo — conversão de lead, envio de proposta,
aceite/rejeição, geração de PDF, disparo de automação — usam **idempotência por estado**,
não chave de requisição:

1. o serviço lê o estado atual do agregado;
2. se o estado alvo já foi atingido pelo mesmo insumo, **devolve o resultado existente**
   com `200`, sem duplicar efeito e sem erro;
3. se o estado atual é incompatível com a transição, `ConflictException` → `409` com `code`
   semântico.

A garantia é reforçada no banco (unique constraint ou FK para o resultado), não apenas por
checagem em memória.

`Idempotency-Key` **não** é o padrão. Só entra se aparecer um fluxo em que o estado não
basta para reconhecer a repetição — por exemplo, endpoint público chamado por terceiros.

---

## 7) Naming e forma dos endpoints

- `/api/v1/<recurso-plural-kebab-case>`; sub-recursos aninhados
  (`/api/v1/opportunities/{id}/estimates`).
- Comandos de lifecycle são sub-recursos verbais em `POST`
  (`POST /api/v1/proposals/{id}/send`), não `PATCH` com campo mágico.
- `GET` é sempre seguro, sem efeito colateral — nem "marcar como visto".
- JSON camelCase nos dois sentidos; datas em UTC ISO-8601; enums serializados como string.

---

## 8) Evolução de DTO sem quebrar o frontend

Aditivo (campo opcional novo, endpoint novo) é livre.

Quebra-contrato (remover campo, tornar obrigatório, mudar tipo, renomear) exige janela:

1. adicionar o novo;
2. passar o frontend a consumi-lo;
3. marcar o antigo como deprecated na documentação da API;
4. remover em Issue posterior, com a remoção declarada no PR.

**Um PR de backend não remove um campo que o frontend ainda lê.**

---

## 9) Gates antes do merge

| Gate | Comando |
| --- | --- |
| Build | `dotnet build LeadsApi.sln -c Release` |
| Testes | `dotnet test tests/BeTre.Leads.Tests -c Release` |

