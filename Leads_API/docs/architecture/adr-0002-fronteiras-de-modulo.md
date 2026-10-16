# ADR-0002 — Fronteiras dos módulos do CRM e comunicação entre eles

- **Status:** Aceita
- **Epic:** E01 (define), E04–E13 (consomem)
- **Issue:** Leads_API#16

## Contexto

`Application` e `Infrastructure` já estão divididos em módulos (`Leads`, `Companies`,
`Contacts`, `Opportunities`, `Activities`, `Estimates`, `Proposals`, `RateCard`,
`ServiceCatalog`, `PricingTemplates`, `Timeline`, `Deduplication`, `GlobalSearch`,
`Notifications`, `Users`, `Lgpd`, `CommercialRecords`, `Crm`). As próximas Epics adicionam
`Communication` e aprofundam `Timeline`, `Pricing` e `Proposals`.

Sem uma regra de comunicação, o caminho de menor esforço é um serviço de módulo injetar o
repositório de outro módulo, e em pouco tempo qualquer módulo lê qualquer tabela.

## Decisão

### 1. Mapa de módulos e donos de dados

Cada tabela tem **um único módulo dono**. Só o módulo dono escreve nela.

| Módulo | Agregados/tabelas que possui |
| --- | --- |
| `Leads` | `Leads` |
| `Companies` | `Companies` |
| `Contacts` | `Contacts` |
| `Opportunities` | `Opportunities`, `OpportunityStages`, `OpportunityCategories`, `OpportunityStageHistory`, `OpportunityTimelineEvents` |
| `Activities` | `Activities` |
| `ServiceCatalog` | `ServiceCatalogItems` |
| `RateCard` | `LaborRoles`, `RateCardRates` |
| `PricingTemplates` | `PricingTemplates` |
| `Estimates` | `Estimates`, `EstimateLines`, `EstimateAssumptions`, `EstimateOutOfScope` |
| `Proposals` | `Proposals`, `ProposalItems`, `ProposalSections` (e o que E10 acrescentar) |
| `CommercialRecords` | `Notes`, `AttachmentMetadata` |
| `Timeline` | modelo de timeline comercial cross-entity |
| `Notifications` | `Notifications` |
| `Users` | `Users`, `Roles`, `UserRoles` |
| `Auth` (Infrastructure) | `RefreshTokens`, `LoginLockouts` |
| `Audit` | `AuditLogs` |
| `Deduplication`, `GlobalSearch`, `Crm`, `Lgpd` | **nenhuma** — são módulos de leitura/orquestração |

Módulos de leitura (`GlobalSearch`, `Crm`, `Deduplication`) podem consultar tabelas de
outros módulos **somente para leitura**, através de repositórios próprios e projeções.
Eles nunca escrevem fora do seu escopo.

### 2. Como um módulo fala com outro

Em ordem de preferência:

1. **Nada.** Se o dado já está no DTO que o caller possui, não busque de novo.
2. **Porta declarada pelo consumidor.** O módulo consumidor declara a interface mínima de
   que precisa em `Application/Modules/<Consumidor>/Interfaces`, e o módulo dono (ou a
   `Infrastructure`) fornece a implementação. Ex.: conversão de Lead precisa criar uma
   Company — a interface expressa "criar empresa a partir de dados do lead", não expõe o
   `DbSet<Company>`.
3. **Serviço público do módulo dono.** Injetar `ICompanyService` em `LeadService` é
   aceitável quando a operação já existe e carrega as invariantes corretas.
4. **Repositório de outro módulo.** **Proibido**, exceto nos módulos de leitura acima.

### 3. Composição transacional entre módulos

Quando uma operação atravessa módulos (converter Lead → Company + Contact + Opportunity +
Timeline), a orquestração fica no **módulo que define a intenção de negócio** (`Leads`,
no exemplo), dentro de uma única unidade de trabalho
(ver [ADR-0003](adr-0003-transacoes-e-consistencia.md)). Não criamos um módulo
"Orchestration" genérico.

### 4. Timeline e Notifications são consumidos, nunca invadidos

Qualquer módulo pode **emitir** um fato para a timeline e uma notificação, através das
portas dos módulos `Timeline` e `Notifications`. Nenhum módulo escreve nas tabelas desses
módulos diretamente, e a timeline nunca é usada como armazenamento de estado de negócio —
ver [ADR-0004](adr-0004-timeline-e-auditlog.md).

### 5. Referências comerciais compartilhadas

Origem comercial, motivos de perda/desqualificação, categorias e estágios são
**dados de referência configuráveis**, com um módulo dono e um CRUD administrativo único
(E04). Módulos consumidores referenciam por FK e nunca duplicam a lista em enum ou string
literal espalhada.

### 6. Regra de crescimento

Um novo módulo só nasce quando existe (a) um conjunto de tabelas com dono claro **ou**
(b) uma linguagem de negócio própria que não cabe em nenhum módulo existente. "Tem muitos
arquivos" não é motivo para criar módulo; "está no módulo errado" é.

## Consequências

- **Positivas:** cada Issue sabe onde escrever; migrations passam a ter dono; a superfície
  de acoplamento é revisável em PR.
- **Custo aceito:** algumas portas parecem redundantes no começo (uma interface com um
  método). É o que mantém o grafo de dependência entre módulos legível.
- **Risco controlado:** módulos de leitura têm licença explícita para consultar fora do
  seu escopo — e apenas eles.

## Não é escopo

- Separar módulos em bancos ou schemas distintos.
- Introduzir um barramento de eventos entre módulos.
- Renomear módulos existentes por consistência estética.
