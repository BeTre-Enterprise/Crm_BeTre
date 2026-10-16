# CRM-009 - Qualificacao de lead

Fluxo transacional para converter um lead em registros comerciais:

1. Carrega o lead.
2. Cria ou vincula uma company.
3. Cria ou vincula um contact.
4. Cria uma opportunity aberta no pipeline.
5. Marca o lead como processado/qualificado e salva as referencias de conversao.
6. Registra AuditLog com old/new values e metadata contendo os IDs envolvidos.

Endpoint:

```http
POST /api/v1/admin/leads/{id}/qualify
Authorization: Bearer {token}
Content-Type: application/json
```

Permissoes:

- `Admin` e `Comercial`: podem qualificar.
- `Leitura`: somente leitura, nao pode qualificar.

Payload criando company/contact:

```json
{
  "ownerUserId": "00000000-0000-0000-0000-000000000000",
  "company": {
    "name": "Acme"
  },
  "contact": {
    "name": "Ana Silva",
    "email": "ana@example.com"
  },
  "opportunity": {
    "title": "CRM rollout",
    "expectedValue": 25000,
    "probability": 0.5
  }
}
```

Payload vinculando company/contact existentes:

```json
{
  "company": {
    "companyId": "00000000-0000-0000-0000-000000000000"
  },
  "contact": {
    "contactId": "11111111-1111-1111-1111-111111111111"
  },
  "opportunity": {
    "title": "Expansion",
    "stageId": "10000000-0000-0000-0000-000000000001",
    "probability": 0.35
  }
}
```

Resposta:

```json
{
  "leadId": "00000000-0000-0000-0000-000000000000",
  "companyId": "11111111-1111-1111-1111-111111111111",
  "contactId": "22222222-2222-2222-2222-222222222222",
  "opportunityId": "33333333-3333-3333-3333-333333333333",
  "qualifiedAt": "2026-04-27T13:21:26Z",
  "status": "Lead qualified and converted to company, contact and opportunity."
}
```

Regras:

- Lead descartado nao pode ser qualificado.
- Lead ja qualificado retorna conflito e nao duplica conversao.
- Se `company.companyId` nao vier, cria company usando `Lead.Company` ou `company.name`.
- Se `contact.contactId` nao vier, cria contact usando dados do lead e/ou payload.
- Se `opportunity.stageId` nao vier, usa o stage ativo com menor `SortOrder`.
- Qualificacao atualiza `QualifiedAt`, `QualifiedByUserId`, `ConvertedCompanyId`, `ConvertedContactId` e `ConvertedOpportunityId`.
