# CRM-012 - LaborRoles + RateCard

Modulo para modelar perfis de mao de obra e valores por hora com vigencia.

## Modelos

### `crm.LaborRoles`

- `Id`
- `Name` unico
- `Level`
- `Description`
- `IsActive`
- `CreatedAt`
- `UpdatedAt`

### `crm.RateCardRates`

- `Id`
- `LaborRoleId`
- `HourlyRate`
- `Currency` com default `BRL`
- `ValidFrom`
- `ValidTo`
- `Notes`
- `CreatedAt`

## Regras

- `HourlyRate` deve ser maior que zero.
- `Currency` e normalizada para uppercase; se ausente, usa `BRL`.
- `ValidTo`, quando informado, deve ser maior ou igual a `ValidFrom`.
- Nao e permitido sobrepor vigencias para o mesmo `LaborRoleId` e `Currency`.
- Rate vigente: `ValidFrom <= referenceDate` e (`ValidTo` nulo ou `referenceDate <= ValidTo`).
  As duas fronteiras sao inclusivas.
- O papel precisa estar ativo para receber faixa nova. Papel inativo saiu de linha, e
  precificar a hora dele criaria uma faixa que ninguem pode aplicar (Issue #54).

### Vigencia e historico (Issue #55)

A faixa nao e um cadastro, e um trecho de historico: a linha da estimativa guarda o valor
aplicado, mas nao guarda de onde ele veio. Quem pergunta "por que esta hora custou 180" so
encontra a resposta na faixa que estava vigente naquele dia.

| Estado da faixa | O que aceita mudar |
| --- | --- |
| Ainda nao comecou (`ValidFrom` no futuro) | Tudo. E um reajuste agendado; nada foi cobrado com ele. |
| Vigente (`ValidFrom` no passado, sem fim ou com fim futuro) | `Notes` e o fim da vigencia, para frente. Valor, moeda, papel e inicio ficam congelados. |
| Encerrada (`ValidTo` antes de hoje) | Apenas `Notes`. |

- **Reajuste e faixa nova**, nao edicao da antiga. `POST /api/v1/rate-card/{id}/close` encerra
  a que valia; `POST /api/v1/rate-card` cadastra a nova.
- **Encerrar para tras e recusado**: deixaria orfas as estimativas montadas no intervalo que
  sumiu. As comparacoes de fronteira sao por dia, e nao por instante — a vigencia e uma
  fronteira de calendario, e comparar por instante faria "encerrar agora" ser recusado como
  passado pelos milissegundos gastos no caminho.
- **Hard delete** so para a faixa que ainda nao entrou em vigor.
- **Concorrencia**: `UX_RateCardRates_OpenPeriod` (filtrado por `ValidTo IS NULL`) e
  `UX_RateCardRates_Start` garantem no banco o que a checagem de sobreposicao nao conseguia
  garantir sozinha — ela le e depois escreve, e duas gravacoes simultaneas do mesmo reajuste
  passavam as duas. Com duas faixas vigentes para o mesmo papel/moeda, toda estimativa nova
  daquele papel passa a ser recusada com "ha mais de um preco vigente".
  Sobreposicao parcial entre dois periodos fechados gravados no mesmo instante continua
  dependendo da checagem de aplicacao: exclusao por intervalo nao se expressa como indice
  unico no SQL Server.
## Endpoints

Todos exigem JWT.

Leitura: `Admin`, `Comercial`, `Leitura`.

Escrita: `Admin`, `Comercial`.

### LaborRoles

- `GET /api/v1/labor-roles?page&pageSize&query&isActive&sortBy&sortDir`
- `GET /api/v1/labor-roles/{id}`
- `POST /api/v1/labor-roles`
- `PUT /api/v1/labor-roles/{id}`
- `POST /api/v1/labor-roles/{id}/deactivate`
- `POST /api/v1/labor-roles/{id}/activate`
- `DELETE /api/v1/labor-roles/{id}?reason=...` — `catalog.delete`. So o papel que nenhuma
  linha de estimativa e nenhuma faixa de preco citam (Issue #54).

Payload:

```json
{
  "name": "Dev .NET Pleno",
  "level": "Pleno",
  "description": "Backend .NET delivery"
}
```

### RateCard

- `GET /api/v1/rate-card?page&pageSize&laborRoleId&currency&referenceDate&sortBy&sortDir`
- `GET /api/v1/rate-card/{id}`
- `GET /api/v1/rate-card/current?laborRoleId={id}&referenceDate=2026-05-10T00:00:00Z&currency=BRL`
  — `referenceDate` e opcional; sem ela, a resposta e o preco de agora.
- `POST /api/v1/rate-card`
- `PUT /api/v1/rate-card/{id}`
- `POST /api/v1/rate-card/{id}/close` — encerra a vigencia. Corpo opcional
  `{ "validTo": null, "notes": null }`; `validTo` nulo significa "para de valer agora".
- `DELETE /api/v1/rate-card/{id}`

Payload:

```json
{
  "laborRoleId": "00000000-0000-0000-0000-000000000000",
  "hourlyRate": 180,
  "currency": "BRL",
  "validFrom": "2026-01-01T00:00:00Z",
  "validTo": null,
  "notes": "Default commercial rate"
}
```

## Auditoria

Gerada para:

- `LaborRoleCreate`
- `LaborRoleUpdate`
- `LaborRoleDeactivate`
- `LaborRoleActivate`
- `LaborRoleDelete`
- `RateCardCreate`
- `RateCardUpdate`
- `RateCardClose`
- `RateCardDelete`
