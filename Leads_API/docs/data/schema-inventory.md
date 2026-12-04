# Inventário do schema atual — Leads_API

> **Documento derivado.** Gerado a partir de
> `src/BeTre.Leads.Infrastructure/Persistence/Migrations/LeadsDbContextModelSnapshot.cs`,
> que reflete o modelo do `LeadsDbContext` na migration `20261204201440_CRM002_WhatsAppHumanService`.
> A paridade entre este documento e o modelo real é verificada por
> `tests/BeTre.Leads.Tests/Architecture/SchemaInventoryTests.cs`, que falha quando uma
> tabela ou coluna do modelo não está descrita aqui.

Este inventário é a base factual das Issues de evolução de dados. Ele responde
**"o que existe hoje"**; o **"para onde vai"** está em
[`compatibility-map.md`](compatibility-map.md) e o **"por que está assim"** — cascata,
concorrência e índice — está em [`referential-integrity.md`](referential-integrity.md).

- Entidades mapeadas: **40**
- Migrations aplicadas: **3** (`20261016063712_CRM000_InitialPostgres`, `20261202032351_CRM001_WhatsAppConversations`, `20261204201440_CRM002_WhatsAppHumanService`)
- Provider: PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL` 8.0.11)

## Convenções observadas no modelo atual

- Chave primária: `Guid` (`uniqueidentifier`) em todas as tabelas de negócio, gerado pela aplicação. Colunas de PK são obrigatórias por definição e aparecem marcadas como tal.
- Timestamps: `CreatedAt` com `HasDefaultValueSql("SYSUTCDATETIME()")`, `UpdatedAt` nullable, ambos `datetime2` em UTC.
- Soft delete: par `IsDeleted` (`bit`, default `false`) + `DeletedAt` (`datetime2` nullable).
- Fila de triagem: `Priority` (`int`, ordenável por urgência), `Score`, `ScoreVersion` e
  `ScoreUpdatedAt` em `Leads`. O porquê de cada um está em [`lead-triage.md`](lead-triage.md).
- Concorrência otimista: coluna `RowVersion` (`rowversion`) — presente apenas onde indicado abaixo.
- Enums de domínio são persistidos como **string** (`nvarchar`), não como `int`.
- Mapeamento é sempre por Fluent API; não há data annotation de persistência no `Domain` (ADR-0001).
- **Schemas:** o CRM vive em `crm`; `Leads` permanece em `dbo` por ser anterior à introdução do schema `crm`, e `dbo.__EFMigrationsHistory` guarda o histórico de migrations. Consultas manuais e scripts precisam qualificar o schema corretamente.
- Query filter de soft delete (`HasQueryFilter(x => !x.IsDeleted)`) está configurado exatamente nas 8 entidades que possuem `IsDeleted`: `Activity`, `Company`, `Contact`, `Estimate`, `Lead`, `Note`, `Opportunity` e `Proposal`. Consultas que precisam enxergar registros excluídos usam `IgnoreQueryFilters()` explicitamente.

## Índice de tabelas

| Tabela | Schema | Entidade | Colunas | Índices | FKs | Soft delete | RowVersion |
| --- | --- | --- | ---: | ---: | ---: | :---: | :---: |
| `Activities` | `crm` | `Activity` | 34 | 14 | 6 | sim | sim |
| `AttachmentMetadata` | `crm` | `AttachmentMetadata` | 12 | 2 | 1 | — | — |
| `AuditLogs` | `crm` | `AuditLog` | 14 | 4 | 0 | — | — |
| `AuthLoginLockouts` | `crm` | `LoginLockout` | 11 | 2 | 0 | — | sim |
| `Companies` | `crm` | `Company` | 18 | 8 | 1 | sim | sim |
| `CommercialSources` | `crm` | `CommercialSource` | 8 | 3 | 0 | — | — |
| `Contacts` | `crm` | `Contact` | 20 | 7 | 2 | sim | sim |
| `EstimateAssumptions` | `crm` | `EstimateAssumption` | 3 | 1 | 1 | — | — |
| `EstimateLines` | `crm` | `EstimateLine` | 7 | 2 | 2 | — | — |
| `EstimateOutOfScope` | `crm` | `EstimateOutOfScope` | 3 | 1 | 1 | — | — |
| `Estimates` | `crm` | `Estimate` | 20 | 4 | 1 | sim | sim |
| `LaborRoles` | `crm` | `LaborRole` | 7 | 2 | 0 | — | — |
| `LeadDisqualificationReasons` | `crm` | `LeadDisqualificationReason` | 8 | 3 | 0 | — | — |
| `Leads` | `dbo` | `Lead` | 45 | 13 | 7 | sim | sim |
| `Notes` | `crm` | `Note` | 9 | 2 | 1 | sim | — |
| `NotificationPreferences` | `crm` | `NotificationPreference` | 6 | 1 | 1 | — | — |
| `Notifications` | `crm` | `Notification` | 16 | 6 | 1 | — | — |
| `Opportunities` | `crm` | `Opportunity` | 24 | 11 | 7 | sim | sim |
| `OpportunityCategories` | `crm` | `OpportunityCategory` | 6 | 2 | 0 | — | — |
| `OpportunityLossReasons` | `crm` | `OpportunityLossReason` | 8 | 3 | 0 | — | — |
| `OpportunityStageHistory` | `crm` | `OpportunityStageHistory` | 7 | 5 | 4 | — | — |
| `OpportunityStages` | `crm` | `OpportunityStage` | 8 | 1 | 0 | — | — |
| `OpportunityStakeholders` | `crm` | `OpportunityStakeholder` | 9 | 3 | 2 | — | sim |
| `OpportunityTerms` | `crm` | `OpportunityTerm` | 18 | 1 | 1 | — | sim |
| `OpportunityTimelineEvents` | `crm` | `OpportunityTimelineEvent` | 11 | 3 | 3 | — | — |
| `PricingTemplates` | `crm` | `PricingTemplate` | 10 | 2 | 0 | — | — |
| `ProposalItems` | `crm` | `ProposalItem` | 8 | 2 | 2 | — | — |
| `ProposalSections` | `crm` | `ProposalSection` | 7 | 1 | 1 | — | — |
| `ProposalVersions` | `crm` | `ProposalVersion` | 32 | 3 | 0 | — | — |
| `Proposals` | `crm` | `Proposal` | 33 | 5 | 1 | sim | sim |
| `RateCardRates` | `crm` | `RateCardRate` | 8 | 3 | 1 | — | — |
| `RefreshTokens` | `crm` | `RefreshToken` | 7 | 2 | 1 | — | — |
| `Roles` | `crm` | `Role` | 2 | 1 | 0 | — | — |
| `ServiceCatalogItems` | `crm` | `ServiceCatalogItem` | 10 | 4 | 0 | — | — |
| `TimelineEvents` | `crm` | `TimelineEvent` | 18 | 7 | 2 | — | — |
| `UserRoles` | `crm` | `UserRole` | 2 | 1 | 2 | — | — |
| `Users` | `crm` | `User` | 7 | 1 | 0 | — | — |

## Detalhamento por tabela

### `Activities`

Entidade: `BeTre.Leads.Domain.Activities.Activity`  
Nome qualificado: `crm.Activities`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Body` | `nvarchar(4000)` | — | — | — |
| `CancellationReason` | `nvarchar(500)` | — | — | motivo do cancelamento; nulo quando não foi cancelada |
| `CancelledAt` | `datetime2` | — | — | UTC |
| `CompanyId` | `uniqueidentifier` | — | — | — |
| `CompletedAt` | `datetime2` | — | — | UTC |
| `CompletedByUserId` | `uniqueidentifier` | — | — | quem concluiu; nem sempre é o dono |
| `ContactId` | `uniqueidentifier` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `CustomLabel` | `nvarchar(60)` | — | — | rótulo livre do tipo; o filtro continua sendo `Type` |
| `DeletedAt` | `datetime2` | — | — | — |
| `DueAt` | `datetime2` | — | — | — |
| `EndAt` | `datetime2` | — | — | fim agendado; nulo quando não há duração declarada |
| `IsAllDay` | `bit` | sim | `false` | quando `1`, a hora gravada não tem significado |
| `IsDeleted` | `bit` | — | `false` | — |
| `LeadId` | `uniqueidentifier` | — | — | — |
| `OccurredAt` | `datetime2` | — | — | — |
| `OpportunityId` | `uniqueidentifier` | — | — | — |
| `Outcome` | `nvarchar(20)` | — | — | `Successful`, `NoAnswer`, `Rescheduled`, `Declined`, `NotApplicable` |
| `OutcomeNotes` | `nvarchar(2000)` | — | — | — |
| `OwnerUserId` | `uniqueidentifier` | — | — | — |
| `Priority` | `nvarchar(20)` | sim | `"Normal"` | `Low`, `Normal`, `High`, `Urgent`; sentinela fora do enum na configuração impede que `Low` vire `Normal` |
| `Recurrence` | `nvarchar(20)` | sim | `"None"` | `None`, `Daily`, `Weekly`, `Monthly` |
| `RecurrenceInterval` | `int` | sim | `1` | multiplicador da frequência (`Weekly` com `2` é quinzenal) |
| `RecurrenceUntil` | `datetime2` | — | — | data em que a série para; nulo para no teto de 500 ocorrências |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `SeriesId` | `uniqueidentifier` | — | — | identidade da série; nulo em atividade avulsa |
| `SeriesSequence` | `int` | sim | `0` | posição na série a partir de 1; `0` quando não há série |
| `StartAt` | `datetime2` | — | — | início agendado; preenchido pela CRM048 a partir de `COALESCE(OccurredAt, DueAt)` |
| `Status` | `nvarchar(20)` | sim | `"Open"` | `Open`, `InProgress`, `Done`, `Cancelled`; os dois primeiros contam como abertos |
| `Subject` | `nvarchar(180)` | sim | — | — |
| `TimeZoneId` | `nvarchar(60)` | — | — | fuso do combinado; o instante está em UTC. Nulo = fuso padrão da operação |
| `Type` | `nvarchar(20)` | sim | — | `Call`, `Email`, `Meeting`, `Note`, `Task`, `Message`, `WhatsApp`, `FollowUp`, `Reminder`, `Appointment` |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`CompanyId`) — nome `IX_Activities_CompanyId`
- (`ContactId`) — nome `IX_Activities_ContactId`
- (`IsDeleted`) — nome `IX_Activities_IsDeleted`
- (`LeadId`) — nome `IX_Activities_LeadId`
- (`OpportunityId`) — nome `IX_Activities_OpportunityId`
- (`OwnerUserId`) — nome `IX_Activities_OwnerUserId`
- (`Status`) — nome `IX_Activities_Status`
- (`Type`) — nome `IX_Activities_Type`
- (`CompletedByUserId`) — nome `IX_Activities_CompletedByUserId`
- (`Priority`) — nome `IX_Activities_Priority`
- (`Status`, `DueAt`) — nome `IX_Activities_Status_DueAt`
- (`OwnerUserId`, `Status`, `DueAt`) — nome `IX_Activities_Owner_Status_DueAt`
- (`OwnerUserId`, `Status`, `StartAt`) — nome `IX_Activities_Owner_Status_StartAt`
- (`SeriesId`, `SeriesSequence`) — nome `UX_Activities_SeriesId_SeriesSequence`, **único**,
  filtrado por `[SeriesId] IS NOT NULL`. É o que impede a recorrência de duplicar por retry:
  a mesma posição da mesma série não pode ser gravada duas vezes. O filtro existe porque
  atividade avulsa não tem série — sem ele, todas colidiriam entre si em `(NULL, 0)`.

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `CompanyId` | `Company` | — | `NoAction` |
| `CompletedByUserId` | `User` | — | `NoAction` |
| `ContactId` | `Contact` | — | `NoAction` |
| `LeadId` | `Lead` | — | `NoAction` |
| `OpportunityId` | `Opportunity` | — | `NoAction` |
| `OwnerUserId` | `User` | — | `NoAction` |

### `AttachmentMetadata`

Entidade: `BeTre.Leads.Domain.CommercialRecords.AttachmentMetadata`  
Nome qualificado: `crm.AttachmentMetadata`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Checksum` | `nvarchar(64)` | — | — | SHA-256 hex do conteúdo; nulo em anexo por referência externa e nos registros anteriores a `CRM034` |
| `ContentType` | `nvarchar(120)` | sim | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `EntityId` | `uniqueidentifier` | — | — | — |
| `EntityType` | `nvarchar(60)` | sim | — | — |
| `ExternalReference` | `nvarchar(1000)` | — | — | — |
| `FileName` | `nvarchar(260)` | sim | — | — |
| `Notes` | `nvarchar(1000)` | — | — | — |
| `SizeBytes` | `bigint` | — | — | — |
| `StorageKey` | `nvarchar(500)` | — | — | — |
| `UploadedByUserId` | `uniqueidentifier` | — | — | — |

Índices:

- (`UploadedByUserId`) — nome `IX_AttachmentMetadata_UploadedByUserId`
- (`EntityType`, `EntityId`, `CreatedAt`) — nome `IX_AttachmentMetadata_Entity_CreatedAt`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `UploadedByUserId` | `User` | sim | `Restrict` |

### `AuditLogs`

Entidade: `BeTre.Leads.Domain.Audit.AuditLog`  
Nome qualificado: `crm.AuditLogs`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Action` | `nvarchar(80)` | sim | — | — |
| `ActorEmail` | `nvarchar(254)` | — | — | — |
| `ActorUserId` | `uniqueidentifier` | — | — | — |
| `EntityId` | `nvarchar(120)` | — | — | — |
| `EntityType` | `nvarchar(120)` | sim | — | — |
| `Ip` | `nvarchar(64)` | — | — | — |
| `MetadataJson` | `nvarchar(max)` | — | — | — |
| `NewValuesJson` | `nvarchar(max)` | — | — | — |
| `OccurredAt` | `datetime2` | — | — | — |
| `OldValuesJson` | `nvarchar(max)` | — | — | — |
| `RequestId` | `nvarchar(100)` | sim | — | — |
| `TraceId` | `nvarchar(120)` | sim | — | — |
| `UserAgent` | `nvarchar(500)` | — | — | — |

Índices:

- (`Action`) — nome `IX_AuditLogs_Action`
- (`ActorUserId`) — nome `IX_AuditLogs_ActorUserId`
- (`OccurredAt`) — nome `IX_AuditLogs_OccurredAt`
- (`EntityType`, `EntityId`) — nome `IX_AuditLogs_Entity`

### `AuthLoginLockouts`

Entidade: `BeTre.Leads.Domain.Auth.LoginLockout`  
Nome qualificado: `crm.AuthLoginLockouts`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAtUtc` | `datetime2` | — | — | — |
| `EmailHash` | `nvarchar(64)` | sim | — | — |
| `FailedCount` | `int` | — | — | — |
| `LastFailedAtUtc` | `datetime2` | — | — | — |
| `LastIpAddress` | `nvarchar(64)` | — | — | — |
| `LockedUntilUtc` | `datetime2` | — | — | — |
| `LockoutLevel` | `int` | — | — | — |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `UpdatedAtUtc` | `datetime2` | — | — | — |
| `WindowStartedAtUtc` | `datetime2` | — | — | — |

Índices:

- (`EmailHash`) — **único** — nome `UX_AuthLoginLockouts_EmailHash`
- (`LockedUntilUtc`) — nome `IX_AuthLoginLockouts_LockedUntilUtc`

### `CommunicationPreferences`

Entidade: `BeTre.Leads.Domain.Communication.CommunicationPreference`  
Nome qualificado: `crm.CommunicationPreferences`  
Chave primária: `Id`

> O estado efetivo do que cada contato aceita receber, por canal e finalidade (CRM071,
> Issue #71).
>
> **Uma linha por contato, canal e finalidade.** Quem aceitou receber e-mail não aceitou
> receber WhatsApp, e quem aceitou novidade comercial não autorizou nada além disso. Um "aceita
> receber" único transformaria um consentimento em vários.
>
> `Purpose` nulo significa **o canal inteiro** — é ali que mora o bloqueio geral. "Não me mande
> mais e-mail" não é sobre um assunto, e sim sobre o canal.
>
> `UX_CommunicationPreferences_Contact_Channel_Purpose` existe porque dois pedidos simultâneos
> de opt-out criariam duas linhas, e a leitura passaria a depender de qual delas o banco
> devolvesse primeiro — com chance de devolver a que diz "pode enviar".
>
> Esta tabela é o **estado**; a evidência histórica está em `CommunicationPreferenceChanges` e
> não é sobrescrita.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ContactId` | `uniqueidentifier` | sim | — | FK `Restrict`: apagar o contato apagaria o opt-out, e a pessoa voltaria para a lista de disparo |
| `Channel` | `nvarchar(30)` | sim | — | `Email`, `WhatsApp` |
| `Purpose` | `nvarchar(40)` | — | — | `CommercialRelationship`, `Transactional`; **nulo = canal inteiro** |
| `State` | `nvarchar(20)` | sim | — | `Unknown`, `OptIn`, `OptOut`, `Blocked` |
| `LegalBasis` | `nvarchar(80)` | — | — | obrigatória no `OptIn`: permissão sem base é permissão que ninguém sabe de onde veio |
| `Evidence` | `nvarchar(500)` | — | — | curta de propósito; some na anonimização, o estado não |
| `RecordedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `ChangedAt` | `datetime2` | — | — | — |
| `ChangedByUserId` | `uniqueidentifier` | — | — | — |

### `CommunicationTemplates`

Entidade: `BeTre.Leads.Domain.Communication.Templates.CommunicationTemplate`  
Nome qualificado: `crm.CommunicationTemplates`  
Chave primária: `Id`

> A identidade do template. O **conteúdo** mora em `CommunicationTemplateRevisions`, e a
> separação existe porque as duas coisas mudam por motivos diferentes: trocar uma palavra do
> texto não deveria mexer no código que as automações referenciam.
>
> `Code` é único. Dois templates com o mesmo código fariam a automação pegar um dos dois, e a
> escolha dependeria da ordem em que o banco devolvesse as linhas.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Code` | `nvarchar(60)` | sim | — | único (`UX_CommunicationTemplates_Code`); não muda depois de criado |
| `Name` | `nvarchar(120)` | sim | — | — |
| `Category` | `nvarchar(30)` | sim | — | `PersonBirthday`, `CompanyAnniversary`, `Relationship`, `FollowUp`, `Other` |
| `Channel` | `nvarchar(30)` | sim | — | `Email`, `WhatsApp` |
| `Purpose` | `nvarchar(40)` | sim | — | o mesmo vocabulário de `CommunicationPreferences`, de propósito |
| `IsActive` | `bit` | sim | — | nasce `0`: entre escrever e conferir o preview, o scheduler não deve achar o template pronto |
| `CurrentRevisionNumber` | `int` | sim | — | qual revisão vale hoje |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `CreatedByUserId` | `uniqueidentifier` | — | — | — |
| `UpdatedByUserId` | `uniqueidentifier` | — | — | — |

### `AutomationRules`

Entidade: `BeTre.Leads.Domain.Communication.Automation.AutomationRule`  
Nome qualificado: `crm.AutomationRules`  
Chave primária: `Id`

> O que a tabela **não** tem diz tanto quanto o que ela tem: não há condição, ramificação,
> ordem de passos nem público configurável. Cada um desses campos seria o começo de um
> construtor de fluxo, que está explicitamente fora de escopo. O público sai do próprio tipo.
>
> Nasce `IsActive = 0`. Uma regra que nascesse ligada começaria a mandar mensagem antes de
> alguém conferir qual template ela usa.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Name` | `nvarchar(120)` | sim | — | — |
| `Type` | `nvarchar(40)` | sim | — | `PersonBirthday`, `CompanyAnniversary`, `RelationshipAnniversary` |
| `TemplateId` | `uniqueidentifier` | sim | — | FK `Restrict`: regra ativa apontando para template apagado mandaria mensagem sem conteúdo |
| `IsActive` | `bit` | sim | — | nasce `0` |
| `SendHourLocal` | `int` | sim | — | hora local a partir da qual a regra pode rodar; existe para não mandar felicitação às 3 da manhã |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `CreatedByUserId` | `uniqueidentifier` | — | — | — |
| `UpdatedByUserId` | `uniqueidentifier` | — | — | — |

### `CommunicationDeliveries`

Entidade: `BeTre.Leads.Domain.Communication.Automation.CommunicationDelivery`  
Nome qualificado: `crm.CommunicationDeliveries`  
Chave primária: `Id`

> A linha nasce **antes** da tentativa de entrega, e é essa ordem que sustenta a idempotência.
> `UX_CommunicationDeliveries_IdempotencyKey` é a trava: duas execuções simultâneas do job
> tentam inserir a mesma chave, uma perde, e a que perdeu descobre isso sem ter mandado nada.
> Sem lock distribuído e sem fila.
>
> **Não há corpo nem endereço aqui.** O corpo está na revisão do template, imutável e
> referenciada por número; o endereço está no contato. Copiar os dois criaria uma segunda base
> de dado pessoal, com retenção própria e sem finalidade que a justifique.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `RuleId` | `uniqueidentifier` | sim | — | FK `Restrict` |
| `TemplateId` | `uniqueidentifier` | sim | — | — |
| `TemplateRevisionNumber` | `int` | sim | — | o número basta: a revisão é imutável |
| `ContactId` | `uniqueidentifier` | sim | — | FK `Restrict`: apagar o contato não pode apagar a prova do que ele recebeu |
| `CompanyId` | `uniqueidentifier` | — | — | — |
| `Channel` | `nvarchar(30)` | sim | — | — |
| `Purpose` | `nvarchar(40)` | sim | — | — |
| `Status` | `nvarchar(20)` | sim | — | `Pending`, `Sent`, `Failed`, `Skipped`, `Cancelled` |
| `SkipReason` | `nvarchar(30)` | sim | — | motivo classificado, sem PII |
| `FailureKind` | `nvarchar(20)` | sim | — | `Transient`, `Permanent`, `Configuration` — decide se o retry é seguro |
| `Attempts` | `int` | sim | — | limite de 3 |
| `IdempotencyKey` | `nvarchar(200)` | sim | — | único; regra + contato + ano + canal |
| `OccurrenceYear` | `int` | sim | — | para filtro e diagnóstico |
| `ScheduledFor` | `date` | sim | — | — |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `SentAt` | `datetime2` | — | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

### `CommunicationTemplateRevisions`

Entidade: `BeTre.Leads.Domain.Communication.Templates.CommunicationTemplateRevision`  
Nome qualificado: `crm.CommunicationTemplateRevisions`  
Chave primária: `Id`

> Conteúdo congelado. **Nada aqui é editado** — a entidade não tem um só método de escrita
> depois do construtor. Editar o template cria uma revisão nova; a anterior fica.
>
> A FK é `Cascade` porque a revisão é conteúdo interno do template e ninguém de fora aponta
> para ela hoje. Quando o histórico de envio passar a referenciá-la, essa decisão volta para
> a mesa — e `CascadeSafetyTests` é quem traz o assunto de volta.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `TemplateId` | `uniqueidentifier` | sim | — | FK `Cascade` |
| `Number` | `int` | sim | — | único por template (`UX_CommunicationTemplateRevisions_Template_Number`) |
| `Subject` | `nvarchar(200)` | — | — | obrigatório no e-mail, recusado no WhatsApp |
| `Body` | `nvarchar(8000)` | sim | — | texto puro; vira HTML só na entrega, escapado |
| `AllowedVariables` | `nvarchar(1000)` | sim | — | lista explícita separada por vírgula; inferir do texto faria de cada erro de digitação uma variável válida |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `CreatedByUserId` | `uniqueidentifier` | — | — | — |

### `CommunicationPreferenceChanges`

Entidade: `BeTre.Leads.Domain.Communication.CommunicationPreferenceChange`  
Nome qualificado: `crm.CommunicationPreferenceChanges`  
Chave primária: `Id`

> A evidência histórica. **Nada aqui é editado ou apagado** — a entidade não tem um só método
> de escrita depois do construtor, e é por isso que ela serve como prova: um histórico que pode
> ser corrigido não prova nada.
>
> A FK é `Restrict`, e não `Cascade`: apagar o contato não pode apagar a prova de que ele pediu
> para parar de receber. Evidência que some com o sujeito não serve para nada.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ContactId` | `uniqueidentifier` | sim | — | FK `Restrict` |
| `Channel` | `nvarchar(30)` | sim | — | — |
| `Purpose` | `nvarchar(40)` | — | — | nulo = canal inteiro |
| `PreviousState` | `nvarchar(20)` | — | — | nulo no primeiro registro |
| `State` | `nvarchar(20)` | sim | — | — |
| `LegalBasis` | `nvarchar(80)` | — | — | — |
| `Evidence` | `nvarchar(500)` | — | — | — |
| `Source` | `nvarchar(80)` | sim | — | de onde veio: a tela, o link de descadastro, uma integração |
| `ChangedByUserId` | `uniqueidentifier` | — | — | — |
| `OccurredAt` | `datetime2` | sim | `SYSUTCDATETIME()` | índice `IX_CommunicationPreferenceChanges_Contact_OccurredAt` |

### `ImportantDates`

Entidade: `BeTre.Leads.Domain.ImportantDates.ImportantDate`  
Nome qualificado: `crm.ImportantDates`  
Chave primária: `Id`

> As datas que valem lembrar de um contato ou de uma empresa (CRM070, Issue #70): aniversário
> de pessoa, fundação da empresa, início do relacionamento.
>
> **O ano é opcional, e isso é a regra e não uma conveniência.** Cumprimentar alguém no
> aniversário exige dia e mês; a idade da pessoa não entra na conta. Guardar o ano "porque o
> formulário tinha o campo" é coletar dado pessoal sem finalidade.
>
> **O dono é explícito**, e `CK_ImportantDates_OneOwner` garante que seja exatamente um. Um par
> `EntityType`/`EntityId` solto aceitaria o id de qualquer tabela, e o banco não teria como
> recusar.
>
> **A data não autoriza comunicação.** Saber que hoje é o aniversário de alguém é uma coisa;
> poder escrever para essa pessoa é outra, e quem responde a segunda são as preferências de
> comunicação — não esta tabela.
>
> Aniversário de pessoa é dado pessoal: entra na exportação LGPD e é anonimizado junto com o
> contato. A data da empresa não — empresa não é titular de dado pessoal.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ContactId` | `uniqueidentifier` | — | — | FK `Cascade`; exatamente um dono (`CK_ImportantDates_OneOwner`) |
| `CompanyId` | `uniqueidentifier` | — | — | FK `Cascade`; exatamente um dono |
| `Type` | `nvarchar(40)` | sim | — | `PersonBirthday`, `CompanyAnniversary`, `RelationshipStart`, `Other` |
| `Day` | `int` | sim | — | `CK_ImportantDates_Day` entre 1 e 31; o calendário real é validado no domínio |
| `Month` | `int` | sim | — | `CK_ImportantDates_Month` entre 1 e 12 |
| `Year` | `int` | — | — | **nulo é o caso comum**: só existe quando alguém tem finalidade para ele |
| `Label` | `nvarchar(80)` | — | — | só em `Other`; rótulo em tipo conhecido seria um segundo nome para a mesma coisa |
| `Source` | `nvarchar(200)` | — | — | de onde veio a data — some na anonimização, porque costuma dizer quem informou |
| `IsActive` | `bit` | sim | `1` | data que deixou de valer fica inativa; apagar apagaria também o registro de que alguém informou |
| `CreatedByUserId` | `uniqueidentifier` | — | — | — |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices: `IX_ImportantDates_ContactId`, `IX_ImportantDates_CompanyId` e
`IX_ImportantDates_Month_Day` (filtrado por `IsActive = 1`) — este último existe para a
consulta que de fato acontece: "quem faz aniversário nos próximos dias".

### `CommercialAgreements`

Entidade: `BeTre.Leads.Domain.CommercialAgreements.CommercialAgreement`  
Nome qualificado: `crm.CommercialAgreements`  
Chave primária: `Id`

> A condição comercial aceita, congelada no instante do aceite (CRM062, Issue #66). Marcar a
> proposta como aceita e a oportunidade como ganha não responde *"o que exatamente foi
> fechado"*: a oportunidade continua editável, o catálogo muda de nome e de preço, e a
> proposta pode sair das listas.
>
> **Nada aqui é recalculado, e não há `Update` no domínio.** A única escrita posterior é
> `LegalDocumentAttachmentId`, que aponta para o contrato assinado sem alterar termo nenhum.
> Mudança comercial é versão nova de proposta, e um acordo novo sai dela.
>
> `UX_CommercialAgreements_ProposalId` garante um acordo por proposta aceita: é o que torna o
> retry de aceite inofensivo mesmo quando duas requisições chegam ao mesmo tempo.
>
> Não é contrato jurídico nem módulo financeiro: métricas comerciais podem ler daqui, fatura
> não sai daqui.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ProposalId` | `uniqueidentifier` | sim | — | a versão aceita; único (`UX_CommercialAgreements_ProposalId`) |
| `ProposalIdentityId` | `uniqueidentifier` | sim | — | identidade da linhagem de versões (#61) |
| `VersionNumber` | `int` | sim | — | número da versão aceita |
| `OpportunityId` | `uniqueidentifier` | sim | — | FK `Restrict` |
| `CompanyId` | `uniqueidentifier` | sim | — | — |
| `CompanyName` | `nvarchar(200)` | sim | — | **copiado** no aceite; não resolvido na leitura |
| `OwnerUserId` | `uniqueidentifier` | — | — | quem respondia pelo negócio no fechamento |
| `OwnerName` | `nvarchar(200)` | — | — | copiado no aceite |
| `Currency` | `nvarchar(3)` | sim | `BRL` | — |
| `TotalCost` | `decimal(18,2)` | sim | — | — |
| `MarkupPercent` | `decimal(9,4)` | sim | — | pontos percentuais (CRM052) |
| `GrossPrice` | `decimal(18,2)` | sim | — | — |
| `DiscountAmount` | `decimal(18,2)` | sim | — | — |
| `DiscountDescription` | `nvarchar(500)` | — | — | — |
| `AdjustmentAmount` | `decimal(18,2)` | sim | — | — |
| `AdjustmentDescription` | `nvarchar(500)` | — | — | — |
| `FinalPrice` | `decimal(18,2)` | sim | — | o valor fechado |
| `ValidUntil` | `datetime2` | — | — | até quando a proposta valia quando foi aceita |
| `Notes` | `nvarchar(4000)` | — | — | observações da versão aceita |
| `AcceptedAt` | `datetime2` | sim | — | — |
| `AcceptanceMethod` | `nvarchar(30)` | sim | — | `RecordedInternally` ou `PublicLink` |
| `AcceptanceContext` | `nvarchar(500)` | — | — | contexto do aceite; não é identidade jurídica |
| `LegalDocumentAttachmentId` | `uniqueidentifier` | — | — | ponteiro para o contrato assinado |
| `LegalDocumentAttachedAt` | `datetime2` | — | — | — |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |

### `CommercialAgreementItems`

Entidade: `BeTre.Leads.Domain.CommercialAgreements.CommercialAgreementItem`  
Nome qualificado: `crm.CommercialAgreementItems`  
Chave primária: `Id`

> Cópia dos itens aceitos, com a natureza da #62 preservada. `ProposalItemId` fica para
> rastreabilidade, e nenhum valor é lido de lá.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `AgreementId` | `uniqueidentifier` | sim | — | FK `Cascade` (interno do aggregate) |
| `ProposalItemId` | `uniqueidentifier` | sim | — | rastreabilidade, não fonte de dado |
| `SortOrder` | `int` | sim | — | a ordem aceita (#58) |
| `Title` | `nvarchar(200)` | sim | — | — |
| `Description` | `nvarchar(2000)` | — | — | — |
| `Nature` | `nvarchar(20)` | sim | — | `OneTime`, `Recurring` ou `NonFinancial` |
| `Quantity` | `decimal(18,2)` | sim | — | zero no não financeiro |
| `UnitPrice` | `decimal(18,2)` | sim | — | zero no não financeiro |
| `Total` | `decimal(18,2)` | sim | — | um ciclo no recorrente; zero no não financeiro |
| `RecurrenceFrequency` | `nvarchar(20)` | — | — | — |
| `RecurrenceInterval` | `int` | — | — | — |
| `RecurrenceStartAt` | `datetime2` | — | — | — |
| `RecurrenceEndAt` | `datetime2` | — | — | — |
| `RecurrenceCycleCount` | `int` | — | — | — |
| `IsIndefinite` | `bit` | sim | — | prazo indeterminado declarado |
| `Consideration` | `nvarchar(30)` | — | — | contrapartida do item sem cobrança |
| `ServiceCatalogCode` | `nvarchar(40)` | — | — | snapshot do catálogo |
| `ServiceCatalogName` | `nvarchar(200)` | — | — | snapshot do catálogo |

### `CommercialAgreementParties`

Entidade: `BeTre.Leads.Domain.CommercialAgreements.CommercialAgreementParty`  
Nome qualificado: `crm.CommercialAgreementParties`  
Chave primária: `Id`

> Quem estava do outro lado no fechamento. O nome é copiado junto com o id: um ano depois, o
> contato pode ter saído da empresa, e *"quem aprovou isto"* continua sendo uma pergunta com
> resposta.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `AgreementId` | `uniqueidentifier` | sim | — | FK `Cascade` (interno do aggregate) |
| `ContactId` | `uniqueidentifier` | sim | — | único por acordo |
| `ContactName` | `nvarchar(200)` | sim | — | **copiado** no aceite |
| `Role` | `nvarchar(30)` | sim | — | papel no negócio (#43) |
| `IsPrimary` | `bit` | sim | — | o interlocutor principal |

### `Companies`

Entidade: `BeTre.Leads.Domain.Companies.Company`  
Nome qualificado: `crm.Companies`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Cnpj` | `nvarchar(14)` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `Industry` | `nvarchar(120)` | — | — | — |
| `IsArchived` | `bit` | — | `false` | — |
| `IsDeleted` | `bit` | — | `false` | — |
| `Name` | `nvarchar(160)` | sim | — | — |
| `Notes` | `nvarchar(2000)` | — | — | — |
| `OwnerUserId` | `uniqueidentifier` | — | — | — |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `SizeRange` | `nvarchar(60)` | — | — | — |
| `TradeName` | `nvarchar(160)` | — | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `Website` | `nvarchar(300)` | — | — | — |
| `NormalizedName` | `nvarchar(200)` | — | — | chave normalizada de dedupe, derivada de `Name`, sem acento |
| `NormalizedTradeName` | `nvarchar(200)` | — | — | chave normalizada de dedupe, derivada de `TradeName` |
| `NormalizedDomain` | `nvarchar(255)` | — | — | host extraído de `Website`, sem `www.`, sem porta, sem caminho |

Índices:

- (`NormalizedName`) — nome `IX_Companies_NormalizedName`
- (`NormalizedTradeName`) — nome `IX_Companies_NormalizedTradeName`
- (`NormalizedDomain`) — nome `IX_Companies_NormalizedDomain`
- (`Cnpj`) — **único** — filtro `[Cnpj] IS NOT NULL AND [IsDeleted] = 0` — nome `UX_Companies_Cnpj`
- (`IsArchived`) — nome `IX_Companies_IsArchived`
- (`IsDeleted`) — nome `IX_Companies_IsDeleted`
- (`Name`) — nome `IX_Companies_Name`
- (`OwnerUserId`) — nome `IX_Companies_OwnerUserId`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `OwnerUserId` | `User` | — | `SetNull` |

### `CommercialSources`

Entidade: `BeTre.Leads.Domain.CommercialSources.CommercialSource`  
Nome qualificado: `crm.CommercialSources`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Code` | `nvarchar(60)` | sim | — | identificador estável; é por ele que backfill e integração se referem à origem |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Description` | `nvarchar(500)` | — | — | — |
| `IsActive` | `bit` | — | `true` | inativar tira das novas classificações e preserva o histórico |
| `Name` | `nvarchar(120)` | sim | — | — |
| `SortOrder` | `int` | — | `0` | ordem de exibição |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`Code`) — **único**
- (`Name`) — **único**
- (`IsActive`, `SortOrder`)

### `Contacts`

Entidade: `BeTre.Leads.Domain.Contacts.Contact`  
Nome qualificado: `crm.Contacts`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `AdditionalEmailsJson` | `nvarchar(max)` | — | — | — |
| `CompanyId` | `uniqueidentifier` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `Email` | `nvarchar(254)` | — | — | — |
| `IsDeleted` | `bit` | — | `false` | — |
| `IsPrimary` | `bit` | — | `false` | — |
| `Name` | `nvarchar(160)` | sim | — | — |
| `Notes` | `nvarchar(2000)` | — | — | — |
| `OwnerUserId` | `uniqueidentifier` | — | — | — |
| `Phone` | `nvarchar(40)` | — | — | — |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `Title` | `nvarchar(120)` | — | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `WhatsApp` | `nvarchar(40)` | — | — | — |
| `NormalizedName` | `nvarchar(200)` | — | — | chave normalizada de dedupe, derivada de `Name`, sem acento |
| `NormalizedEmail` | `nvarchar(254)` | — | — | chave normalizada de dedupe, derivada de `Email` |
| `NormalizedPhone` | `nvarchar(30)` | — | — | chave normalizada de dedupe, derivada de `Phone`, sem DDI 55 |
| `NormalizedWhatsApp` | `nvarchar(30)` | — | — | chave normalizada de dedupe, derivada de `WhatsApp` |

Índices:

- (`CompanyId`, `NormalizedEmail`) — nome `IX_Contacts_CompanyId_NormalizedEmail`
- (`CompanyId`, `NormalizedPhone`) — nome `IX_Contacts_CompanyId_NormalizedPhone`
- (`NormalizedEmail`) — nome `IX_Contacts_NormalizedEmail`
- (`CompanyId`) — nome `IX_Contacts_CompanyId`
- (`IsDeleted`) — nome `IX_Contacts_IsDeleted`
- (`OwnerUserId`) — nome `IX_Contacts_OwnerUserId`
- (`CompanyId`, `Email`) — **único** — filtro `[Email] IS NOT NULL AND [IsDeleted] = 0` — nome `UX_Contacts_CompanyId_Email`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `CompanyId` | `Company` | sim | `Restrict` |
| `OwnerUserId` | `User` | — | `SetNull` |

### `EstimateAssumptions`

Entidade: `BeTre.Leads.Domain.Estimates.EstimateAssumption`  
Nome qualificado: `crm.EstimateAssumptions`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `EstimateId` | `uniqueidentifier` | — | — | — |
| `Text` | `nvarchar(1000)` | sim | — | — |

Índices:

- (`EstimateId`) — nome `IX_EstimateAssumptions_EstimateId`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `EstimateId` | `Estimate` | sim | `Cascade` |

### `EstimateLines`

Entidade: `BeTre.Leads.Domain.Estimates.EstimateLine`  
Nome qualificado: `crm.EstimateLines`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Description` | `nvarchar(1000)` | — | — | — |
| `EstimateId` | `uniqueidentifier` | — | — | — |
| `HourlyRateSnapshot` | `decimal(18,2)` | — | — | preço aplicado, congelado na composição |
| `Hours` | `decimal(18,2)` | — | — | — |
| `LaborRoleId` | `uniqueidentifier` | — | — | rastreabilidade da origem; **não** é a fonte do conteúdo histórico |
| `LaborRoleLevel` | `nvarchar(100)` | — | — | nível do papel no momento da composição (CRM053/CRM054) |
| `LaborRoleName` | `nvarchar(200)` | — | — | nome do papel no momento da composição; nulo em linhas cujo papel não existe mais (CRM053/CRM054) |
| `LineTotal` | `decimal(18,2)` | — | — | arredondado em 2 casas, fecha com o total (#56) |
| `SortOrder` | `int` | sim | `0` | posição na composição, 0..n-1 contígua; atribuída pelo agregado (CRM055/CRM056) |

Índices:

- (`EstimateId`) — nome `IX_EstimateLines_EstimateId`
- (`LaborRoleId`) — nome `IX_EstimateLines_LaborRoleId`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `EstimateId` | `Estimate` | sim | `Cascade` |
| `LaborRoleId` | `LaborRole` | sim | `Restrict` |

### `EstimateOutOfScope`

Entidade: `BeTre.Leads.Domain.Estimates.EstimateOutOfScope`  
Nome qualificado: `crm.EstimateOutOfScope`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `EstimateId` | `uniqueidentifier` | — | — | — |
| `Text` | `nvarchar(1000)` | sim | — | — |

Índices:

- (`EstimateId`) — nome `IX_EstimateOutOfScope_EstimateId`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `EstimateId` | `Estimate` | sim | `Cascade` |

### `Estimates`

Entidade: `BeTre.Leads.Domain.Estimates.Estimate`  
Nome qualificado: `crm.Estimates`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `AdjustmentAmount` | `decimal(18,2)` | — | `0m` | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Currency` | `nvarchar(3)` | sim | `"BRL"` | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `DiscountAmount` | `decimal(18,2)` | — | `0m` | — |
| `FinalPrice` | `decimal(18,2)` | — | `0m` | — |
| `GrossPrice` | `decimal(18,2)` | — | `0m` | — |
| `IsDeleted` | `bit` | — | `false` | — |
| `MarkupPercent` | `decimal(9,4)` | — | `0m` | pontos percentuais: `20` são 20% (CRM052) |
| `Notes` | `nvarchar(4000)` | — | — | — |
| `OpportunityId` | `uniqueidentifier` | — | — | — |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `Status` | `nvarchar(20)` | sim | — | — |
| `TotalCost` | `decimal(18,2)` | — | — | — |
| `TotalHours` | `decimal(18,2)` | — | — | — |
| `TotalPrice` | `decimal(18,2)` | — | — | mesmo valor de `FinalPrice`; nome antigo mantido no contrato da API, aposentar é passo Contract (#56) |
| `UpdatedAt` | `datetime2` | — | — | — |
| `ValidUntil` | `datetime2` | — | — | — |
| `Version` | `int` | — | — | — |

Índices:

- (`IsDeleted`) — nome `IX_Estimates_IsDeleted`
- (`OpportunityId`) — nome `IX_Estimates_OpportunityId`
- (`Status`) — nome `IX_Estimates_Status`
- (`OpportunityId`, `Version`) — **único** — nome `UX_Estimates_OpportunityId_Version`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `OpportunityId` | `Opportunity` | sim | `Restrict` |

### `LaborRoles`

Entidade: `BeTre.Leads.Domain.RateCard.LaborRole`  
Nome qualificado: `crm.LaborRoles`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Description` | `nvarchar(2000)` | — | — | — |
| `IsActive` | `bit` | — | `true` | — |
| `Level` | `nvarchar(80)` | — | — | — |
| `Name` | `nvarchar(160)` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`IsActive`) — nome `IX_LaborRoles_IsActive`
- (`Name`) — **único** — nome `UX_LaborRoles_Name`

### `LeadDisqualificationReasons`

Entidade: `BeTre.Leads.Domain.CommercialReasons.LeadDisqualificationReason`  
Nome qualificado: `crm.LeadDisqualificationReasons`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Code` | `nvarchar(60)` | sim | — | identificador estável; é por ele que o backfill se refere ao motivo |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Description` | `nvarchar(500)` | — | — | — |
| `IsActive` | `bit` | — | `true` | inativar tira dos fechamentos novos e preserva o histórico |
| `Name` | `nvarchar(120)` | sim | — | — |
| `SortOrder` | `int` | — | `0` | ordem de exibição |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`Code`) — **único**
- (`Name`) — **único**
- (`IsActive`, `SortOrder`)

### `Leads`

Entidade: `BeTre.Leads.Domain.Leads.Lead`  
Nome qualificado: `dbo.Leads`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CaptchaProvider` | `nvarchar(30)` | — | — | — |
| `CaptchaScore` | `decimal(5,2)` | — | — | — |
| `ClientIp` | `nvarchar(64)` | — | — | — |
| `ClientUserAgent` | `nvarchar(500)` | — | — | — |
| `Company` | `nvarchar(120)` | — | — | — |
| `ConvertedCompanyId` | `uniqueidentifier` | — | — | — |
| `ConvertedContactId` | `uniqueidentifier` | — | — | — |
| `ConvertedOpportunityId` | `uniqueidentifier` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `DiscardReason` | `nvarchar(max)` | — | — | — |
| `Email` | `nvarchar(254)` | sim | — | — |
| `IsDeleted` | `bit` | — | `false` | — |
| `Lang` | `nvarchar(10)` | — | — | — |
| `Message` | `nvarchar(2000)` | sim | — | — |
| `Name` | `nvarchar(120)` | sim | — | — |
| `OwnerUserId` | `uniqueidentifier` | — | — | — |
| `PagePath` | `nvarchar(300)` | — | — | — |
| `PageReferrer` | `nvarchar(500)` | — | — | — |
| `Phone` | `nvarchar(40)` | — | — | — |
| `QualifiedAt` | `datetime2` | — | — | — |
| `QualifiedByUserId` | `uniqueidentifier` | — | — | — |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `Priority` | `int` | sim | — | prioridade comercial escolhida por pessoa; `int` porque a fila ordena por urgência |
| `Score` | `int` | sim | `0` | score determinístico de 0 a 100, recalculado a cada escrita |
| `ScoreVersion` | `int` | sim | `0` | versão das regras que produziram o score; `0` = nunca pontuado |
| `ScoreUpdatedAt` | `datetime2` | — | — | quando o score foi calculado pela última vez |
| `Service` | `nvarchar(120)` | — | — | — |
| `Source` | `nvarchar(60)` | — | — | texto bruto da origem; preservado apos `CRM035` porque carrega o detalhe que a origem estruturada nao tem |
| `SourceId` | `uniqueidentifier` | — | — | FK para `crm.CommercialSources`; nulo quando a origem nao foi informada |
| `DisqualificationReasonId` | `uniqueidentifier` | — | — | FK para `crm.LeadDisqualificationReasons`; nulo enquanto o lead nao foi desqualificado |
| `NormalizedEmail` | `nvarchar(254)` | — | — | chave normalizada de dedupe, derivada de `Email`; sinal de dedupe |
| `NormalizedPhone` | `nvarchar(30)` | — | — | chave normalizada de dedupe, derivada de `Phone`, sem DDI 55 |
| `NormalizedName` | `nvarchar(200)` | — | — | chave normalizada de dedupe, derivada de `Name`, sem acento |
| `NormalizedCompany` | `nvarchar(200)` | — | — | chave normalizada de dedupe, derivada de `Company`, sem acento |
| `SpamScore` | `decimal(5,2)` | — | — | — |
| `Status` | `nvarchar(30)` | sim | `"Created"` | — |
| `Subject` | `nvarchar(120)` | — | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `UtmCampaign` | `nvarchar(120)` | — | — | — |
| `UtmContent` | `nvarchar(120)` | — | — | — |
| `UtmMedium` | `nvarchar(120)` | — | — | — |
| `UtmSource` | `nvarchar(120)` | — | — | — |
| `UtmTerm` | `nvarchar(120)` | — | — | — |

Índices:

- (`ConvertedCompanyId`)
- (`ConvertedContactId`)
- (`ConvertedOpportunityId`)
- (`QualifiedByUserId`)
- (`CreatedAt`, `IsDeleted`) — nome `IX_Leads_CreatedAt_IsDeleted`
- (`Email`, `CreatedAt`) — nome `IX_Leads_Email_CreatedAt`
- (`OwnerUserId`, `CreatedAt`) — nome `IX_Leads_OwnerUserId_CreatedAt`
- (`SourceId`, `CreatedAt`) — nome `IX_Leads_SourceId_CreatedAt`
- (`DisqualificationReasonId`, `CreatedAt`) — nome `IX_Leads_DisqualificationReasonId_CreatedAt`
- (`NormalizedEmail`) — nome `IX_Leads_NormalizedEmail`
- (`NormalizedPhone`) — nome `IX_Leads_NormalizedPhone`
- (`NormalizedName`, `NormalizedCompany`) — nome `IX_Leads_NormalizedName_NormalizedCompany`
- (`Priority`, `Score`, `CreatedAt`) — nome `IX_Leads_Priority_Score_CreatedAt`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `ConvertedCompanyId` | `Company` | — | `NoAction` |
| `ConvertedContactId` | `Contact` | — | `NoAction` |
| `ConvertedOpportunityId` | `Opportunity` | — | `NoAction` |
| `OwnerUserId` | `User` | — | `SetNull` |
| `QualifiedByUserId` | `User` | — | `NoAction` |

### `Notes`

Entidade: `BeTre.Leads.Domain.CommercialRecords.Note`  
Nome qualificado: `crm.Notes`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `CreatedByUserId` | `uniqueidentifier` | — | — | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `EntityId` | `uniqueidentifier` | — | — | — |
| `EntityType` | `nvarchar(60)` | sim | — | — |
| `IsDeleted` | `bit` | — | — | — |
| `Text` | `nvarchar(4000)` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`CreatedByUserId`) — nome `IX_Notes_CreatedByUserId`
- (`EntityType`, `EntityId`, `CreatedAt`) — nome `IX_Notes_Entity_CreatedAt`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `CreatedByUserId` | `User` | sim | `Restrict` |

### `Notifications`

Entidade: `BeTre.Leads.Domain.Notifications.Notification`  
Nome qualificado: `crm.Notifications`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ActionUrl` | `nvarchar(400)` | — | — | rota do front que resolve o aviso |
| `Category` | `nvarchar(20)` | sim | `"Assignment"` | `Assignment`, `Agenda`, `Pipeline`, `Commercial`, `Security`; é a unidade da preferência do usuário |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `DedupeKey` | `nvarchar(200)` | — | — | identidade da causa **incluindo a janela** da regra; linhas anteriores à CRM050 usam `legacy:{Id}` |
| `ExpiresAt` | `datetime2` | — | — | prazo operacional do aviso; nulo = sem prazo |
| `Message` | `nvarchar(1000)` | sim | — | — |
| `MetadataJson` | `nvarchar(max)` | — | — | — |
| `ReadAt` | `datetime2` | — | — | "eu vi" |
| `RelatedEntityId` | `uniqueidentifier` | — | — | — |
| `RelatedEntityType` | `nvarchar(60)` | — | — | — |
| `ResolvedAt` | `datetime2` | — | — | "já não vale". Distinto de `ReadAt`: a causa acabou mesmo que ninguém tenha aberto o sino |
| `Severity` | `nvarchar(20)` | sim | `"Info"` | `Info`, `Warning`, `Critical` |
| `Title` | `nvarchar(160)` | sim | — | — |
| `Type` | `nvarchar(60)` | sim | — | declarado em `NotificationCatalog`; tipo fora do catálogo é recusado no despacho |
| `UserId` | `uniqueidentifier` | — | — | — |

Índices:

- (`UserId`) — nome `IX_Notifications_UserId`
- (`UserId`, `ReadAt`, `CreatedAt`) — nome `IX_Notifications_User_ReadAt_CreatedAt`
- (`UserId`, `ResolvedAt`, `ReadAt`) — nome `IX_Notifications_User_ResolvedAt_ReadAt`
- (`ExpiresAt`) — nome `IX_Notifications_ExpiresAt`
- (`UserId`, `Type`, `RelatedEntityType`, `RelatedEntityId`) — nome `IX_Notifications_User_Type_Related`.
  Era **único** até a CRM049, e essa unicidade significava "avise uma vez e nunca mais":
  uma atividade esquecida há um mês era avisada apenas no primeiro dia. Hoje é índice de
  busca; a unicidade migrou para o índice abaixo, que carrega a janela da regra.
- (`UserId`, `DedupeKey`) — **único** — filtro `[DedupeKey] IS NOT NULL` — nome
  `UX_Notifications_User_DedupeKey`. É a garantia real contra duplicata sob jobs
  concorrentes: a consulta prévia responde "não existe" para os dois.

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `UserId` | `User` | sim | `Cascade` |

### `NotificationPreferences`

Entidade: `BeTre.Leads.Domain.Notifications.NotificationPreference`  
Nome qualificado: `crm.NotificationPreferences`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Category` | `nvarchar(20)` | sim | — | `Assignment`, `Agenda`, `Pipeline`, `Commercial`, `Security` |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `IsEnabled` | `bit` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `UserId` | `uniqueidentifier` | sim | — | — |

**Ausência de linha significa "use o padrão do catálogo", nunca "desligado".** A diferença é
o que faz um padrão novo valer para quem nunca opinou e continuar não valendo para quem
opinou. A tabela nasce vazia de propósito: semeá-la com o padrão de hoje o congelaria para
sempre.

Índices:

- (`UserId`, `Category`) — **único** — nome `UX_NotificationPreferences_User_Category`.
  Duas linhas para a mesma categoria fariam a resposta depender de qual delas a consulta
  encontrasse primeiro.

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `UserId` | `User` | sim | `Cascade` |

### `Opportunities`

Entidade: `BeTre.Leads.Domain.Opportunities.Opportunity`  
Nome qualificado: `crm.Opportunities`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CategoryId` | `uniqueidentifier` | — | — | — |
| `CompanyId` | `uniqueidentifier` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `ExpectedCloseDate` | `datetime2` | — | — | — |
| `ExpectedValue` | `decimal(18,2)` | — | — | — |
| `IsDeleted` | `bit` | — | `false` | — |
| `LostAt` | `datetime2` | — | — | — |
| `LostReason` | `nvarchar(500)` | — | — | texto livre da perda; preservado apos `CRM036` porque carrega o detalhe que o motivo estruturado nao tem |
| `LossReasonId` | `uniqueidentifier` | — | — | FK para `crm.OpportunityLossReasons`; nulo enquanto a oportunidade nao foi perdida |
| `OwnerUserId` | `uniqueidentifier` | — | — | — |
| `PrimaryContactId` | `uniqueidentifier` | — | — | — |
| `Probability` | `decimal(5,4)` | — | — | — |
| `RevenueRecurrence` | `nvarchar(20)` | sim | `"OneTime"` | — |
| `EnteredCurrentStageAt` | `datetime2` | — | — | quando o negócio entrou na etapa atual; backfill em `CRM045` |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `SourceId` | `uniqueidentifier` | — | — | FK para `crm.CommercialSources`; herdada do lead na conversão |
| `ConvertedFromLeadId` | `uniqueidentifier` | — | — | o lead que virou este negócio; sem FK porque `Leads` vive em `dbo` |
| `StageId` | `uniqueidentifier` | — | — | — |
| `Status` | `nvarchar(20)` | sim | — | — |
| `Title` | `nvarchar(180)` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `WonAt` | `datetime2` | — | — | — |

Índices:

- (`CategoryId`) — nome `IX_Opportunities_CategoryId`
- (`CompanyId`) — nome `IX_Opportunities_CompanyId`
- (`IsDeleted`) — nome `IX_Opportunities_IsDeleted`
- (`OwnerUserId`) — nome `IX_Opportunities_OwnerUserId`
- (`PrimaryContactId`)
- (`StageId`) — nome `IX_Opportunities_StageId`
- (`SourceId`, `CreatedAt`) — nome `IX_Opportunities_SourceId_CreatedAt`
- (`ConvertedFromLeadId`) — nome `IX_Opportunities_ConvertedFromLeadId`
- (`Status`) — nome `IX_Opportunities_Status`
- (`Status`, `StageId`, `CreatedAt`) — nome `IX_Opportunities_Status_StageId_CreatedAt`
- (`Status`, `StageId`, `EnteredCurrentStageAt`) — nome `IX_Opportunities_Status_StageId_EnteredCurrentStageAt`
- (`Status`, `OwnerUserId`) — nome `IX_Opportunities_Status_OwnerUserId`
- (`Status`, `ExpectedCloseDate`) — nome `IX_Opportunities_Status_ExpectedCloseDate`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `CategoryId` | `OpportunityCategory` | — | `SetNull` |
| `CompanyId` | `Company` | sim | `Restrict` |
| `OwnerUserId` | `User` | — | `SetNull` |
| `PrimaryContactId` | `Contact` | — | `Restrict` |
| `SourceId` | `CommercialSource` | — | `SetNull` |
| `StageId` | `OpportunityStage` | sim | `Restrict` |

### `OpportunityCategories`

Entidade: `BeTre.Leads.Domain.Opportunities.OpportunityCategory`  
Nome qualificado: `crm.OpportunityCategories`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Description` | `nvarchar(500)` | — | — | — |
| `IsActive` | `bit` | — | `true` | — |
| `Name` | `nvarchar(120)` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`IsActive`)
- (`Name`) — **único**

### `OpportunityLossReasons`

Entidade: `BeTre.Leads.Domain.CommercialReasons.OpportunityLossReason`  
Nome qualificado: `crm.OpportunityLossReasons`  
Chave primária: `Id`

Catálogo separado do de desqualificação de propósito: "sem orçamento" para um lead que nunca
chegou a orçamento não é a mesma resposta comercial que para um negócio que recebeu proposta.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Code` | `nvarchar(60)` | sim | — | identificador estável; é por ele que o backfill se refere ao motivo |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Description` | `nvarchar(500)` | — | — | — |
| `IsActive` | `bit` | — | `true` | inativar tira dos fechamentos novos e preserva o histórico |
| `Name` | `nvarchar(120)` | sim | — | — |
| `SortOrder` | `int` | — | `0` | ordem de exibição |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`Code`) — **único**
- (`Name`) — **único**
- (`IsActive`, `SortOrder`)

### `OpportunityStageHistory`

Entidade: `BeTre.Leads.Domain.Opportunities.OpportunityStageHistory`  
Nome qualificado: `crm.OpportunityStageHistory`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ChangedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `ChangedByUserId` | `uniqueidentifier` | — | — | — |
| `FromStageId` | `uniqueidentifier` | — | — | — |
| `OpportunityId` | `uniqueidentifier` | — | — | — |
| `Reason` | `nvarchar(500)` | — | — | — |
| `ToStageId` | `uniqueidentifier` | — | — | — |

Índices:

- (`ChangedByUserId`)
- (`FromStageId`)
- (`OpportunityId`) — nome `IX_OpportunityStageHistory_OpportunityId`
- (`ToStageId`) — nome `IX_OpportunityStageHistory_ToStageId`
- (`OpportunityId`, `ChangedAt`) — nome `IX_OpportunityStageHistory_OpportunityId_ChangedAt`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `ChangedByUserId` | `User` | — | `SetNull` |
| `FromStageId` | `OpportunityStage` | — | `Restrict` |
| `OpportunityId` | `Opportunity` | sim | `Cascade` |
| `ToStageId` | `OpportunityStage` | sim | `Restrict` |

### `OpportunityStages`

Entidade: `BeTre.Leads.Domain.Opportunities.OpportunityStage`  
Nome qualificado: `crm.OpportunityStages`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `AttentionDays` | `int` | — | — | prazo de atenção da etapa; nulo = sem prazo |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Description` | `nvarchar(500)` | — | — | — |
| `IsActive` | `bit` | — | `true` | — |
| `Name` | `nvarchar(120)` | sim | — | — |
| `SortOrder` | `int` | — | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`SortOrder`) — **único** — nome `IX_OpportunityStages_SortOrder`

### `OpportunityStakeholders`

Entidade: `BeTre.Leads.Domain.Opportunities.Stakeholders.OpportunityStakeholder`  
Nome qualificado: `crm.OpportunityStakeholders`  
Chave primária: `Id`

Quem participa de um negócio e em que papel. Convive com `Opportunities.PrimaryContactId`,
mantido como projeção do participante principal durante a janela de compatibilidade
(`Leads_Web#19`).

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ContactId` | `uniqueidentifier` | sim | — | — |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `IsPrimary` | `bit` | sim | `false` | no máximo um por oportunidade |
| `Notes` | `nvarchar(400)` | — | — | — |
| `OpportunityId` | `uniqueidentifier` | sim | — | — |
| `Role` | `nvarchar(20)` | sim | — | papel no negócio, não cargo na empresa |
| `RowVersion` | `rowversion` | sim | — | concorrência otimista |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`OpportunityId`, `ContactId`) — **único** — nome `UX_OpportunityStakeholders_Opportunity_Contact`
- (`OpportunityId`) — **único**, filtrado por `[IsPrimary] = 1` — nome `UX_OpportunityStakeholders_Primary`
- (`ContactId`) — nome `IX_OpportunityStakeholders_ContactId`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `ContactId` | `Contact` | sim | `Restrict` |
| `OpportunityId` | `Opportunity` | sim | `Cascade` |

### `OpportunityTerms`

Entidade: `BeTre.Leads.Domain.Opportunities.Terms.OpportunityTerm`  
Nome qualificado: `crm.OpportunityTerms`  
Chave primária: `Id`

Os termos comerciais de um negócio: setup, mensalidade, piloto sem cobrança. Convive com
`Opportunities.ExpectedValue` e `Opportunities.RevenueRecurrence` durante a janela de
compatibilidade, que fecha na Issue de migração dos legados (Leads_API#59).

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Amount` | `decimal(18,2)` | — | — | sempre nulo quando `Nature` é `NonFinancial` |
| `Counterpart` | `nvarchar(20)` | — | — | contrapartida de termo sem cobrança |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `Currency` | `nvarchar(3)` | — | — | ISO 4217; `BRL` nesta fase |
| `CycleCount` | `int` | — | — | duração em ciclos |
| `Description` | `nvarchar(400)` | — | — | — |
| `EndDate` | `date` | — | — | duração por data |
| `Frequency` | `nvarchar(20)` | — | — | somente em termo recorrente |
| `IntervalMonths` | `int` | — | — | somente com `Frequency` = `Custom` |
| `IsIndefinite` | `bit` | sim | `false` | prazo indeterminado |
| `Label` | `nvarchar(120)` | sim | — | — |
| `Nature` | `nvarchar(20)` | sim | — | `OneTime`, `Recurring` ou `NonFinancial` |
| `OpportunityId` | `uniqueidentifier` | sim | — | — |
| `RowVersion` | `rowversion` | sim | — | concorrência otimista |
| `SortOrder` | `int` | sim | `0` | ordem de leitura |
| `StartDate` | `date` | — | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`OpportunityId`, `SortOrder`) — nome `IX_OpportunityTerms_OpportunityId_SortOrder`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `OpportunityId` | `Opportunity` | sim | `Cascade` |

### `OpportunityTimelineEvents`

Entidade: `BeTre.Leads.Domain.Opportunities.OpportunityTimelineEvent`  
Nome qualificado: `crm.OpportunityTimelineEvents`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `AttachmentId` | `uniqueidentifier` | — | — | — |
| `AuthorUserId` | `uniqueidentifier` | — | — | — |
| `Channel` | `nvarchar(40)` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Description` | `nvarchar(4000)` | — | — | — |
| `MetadataJson` | `nvarchar(4000)` | — | — | — |
| `OccurredAt` | `datetime2` | — | — | — |
| `OpportunityId` | `uniqueidentifier` | — | — | — |
| `Title` | `nvarchar(160)` | sim | — | — |
| `Type` | `nvarchar(40)` | sim | — | — |

Índices:

- (`AttachmentId`)
- (`AuthorUserId`) — nome `IX_OpportunityTimelineEvents_AuthorUserId`
- (`OpportunityId`, `OccurredAt`) — nome `IX_OpportunityTimelineEvents_Opportunity_OccurredAt`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `AttachmentId` | `AttachmentMetadata` | — | `SetNull` |
| `AuthorUserId` | `User` | sim | `Restrict` |
| `OpportunityId` | `Opportunity` | sim | `Cascade` |

### `PricingTemplates`

Entidade: `BeTre.Leads.Domain.Pricing.PricingTemplate`  
Nome qualificado: `crm.PricingTemplates`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Currency` | `nvarchar(3)` | sim | `"BRL"` | — |
| `DefaultAdjustmentAmount` | `decimal(18,2)` | — | `0m` | — |
| `DefaultDiscountAmount` | `decimal(18,2)` | — | `0m` | — |
| `DefaultMarkupPercent` | `decimal(9,4)` | — | `0m` | pontos percentuais: `20` são 20% (CRM052) |
| `Description` | `nvarchar(1000)` | — | — | — |
| `IsActive` | `bit` | — | `true` | — |
| `Name` | `nvarchar(160)` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`IsActive`) — nome `IX_PricingTemplates_IsActive`
- (`Name`) — nome `IX_PricingTemplates_Name`

### `ProposalItems`

Entidade: `BeTre.Leads.Domain.Proposals.ProposalItem`  
Nome qualificado: `crm.ProposalItems`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Consideration` | `nvarchar(20)` | — | — | contrapartida do item sem cobrança (CRM060) |
| `Description` | `nvarchar(2000)` | — | — | obrigatória no `NonFinancial`: é onde a contrapartida é descrita |
| `Nature` | `nvarchar(20)` | sim | `OneTime` | `OneTime`, `Recurring` ou `NonFinancial` (CRM060) |
| `ProposalId` | `uniqueidentifier` | — | — | — |
| `Quantity` | `decimal(18,2)` | — | — | zero no `NonFinancial`: sem cobrança não é cobrança de zero |
| `RecurrenceCycleCount` | `int` | — | — | fim por número de ciclos; excludente com `RecurrenceEndAt` |
| `RecurrenceEndAt` | `datetime2` | — | — | fim por data; nenhum dos dois significa prazo indeterminado |
| `RecurrenceFrequency` | `nvarchar(20)` | — | — | mesmo vocabulário de `Opportunity.RevenueRecurrence` |
| `RecurrenceInterval` | `int` | — | — | a cada N ocorrências da frequência |
| `RecurrenceStartAt` | `datetime2` | — | — | — |
| `ServiceCatalogCode` | `nvarchar(50)` | — | — | snapshot do catálogo no momento da montagem (CRM060) |
| `ServiceCatalogItemId` | `uniqueidentifier` | — | — | rastreabilidade; **não** é a fonte do conteúdo histórico |
| `ServiceCatalogName` | `nvarchar(200)` | — | — | snapshot do catálogo no momento da montagem (CRM060) |
| `SortOrder` | `int` | sim | `0` | posição no documento; herdada da estimativa na conversão (CRM055/CRM056) |
| `Title` | `nvarchar(300)` | sim | — | — |
| `Total` | `decimal(18,2)` | — | — | um ciclo no recorrente; zero no não financeiro |
| `UnitPrice` | `decimal(18,2)` | — | — | — |

Índices:

- (`ProposalId`) — nome `IX_ProposalItems_ProposalId`
- (`ServiceCatalogItemId`) — nome `IX_ProposalItems_ServiceCatalogItemId`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `ProposalId` | `Proposal` | sim | `Cascade` |
| `ServiceCatalogItemId` | `ServiceCatalogItem` | — | `Restrict` |

### `ProposalSections`

Entidade: `BeTre.Leads.Domain.Proposals.ProposalSection`  
Nome qualificado: `crm.ProposalSections`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Content` | `nvarchar(max)` | sim | — | — |
| `IsActive` | `bit` | — | `true` | — |
| `ProposalId` | `uniqueidentifier` | — | — | — |
| `SortOrder` | `int` | — | — | — |
| `Title` | `nvarchar(160)` | sim | — | — |
| `Type` | `nvarchar(20)` | sim | `"Text"` | — |

Índices:

- (`ProposalId`, `SortOrder`) — **único** — nome `UX_ProposalSections_ProposalId_SortOrder`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `ProposalId` | `Proposal` | sim | `Cascade` |

### `Proposals`

Entidade: `BeTre.Leads.Domain.Proposals.Proposal`  
Nome qualificado: `crm.Proposals`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `AcceptedAt` | `datetime2` | — | — | — |
| `AdjustmentAmount` | `decimal(18,2)` | — | `0m` | — |
| `AdjustmentDescription` | `nvarchar(500)` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Currency` | `nvarchar(3)` | sim | `"BRL"` | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `DerivedFromProposalId` | `uniqueidentifier` | — | — | a versão que originou esta; nulo na primeira do negócio (CRM057) |
| `DiscountAmount` | `decimal(18,2)` | — | `0m` | — |
| `DiscountDescription` | `nvarchar(500)` | — | — | — |
| `FinalPrice` | `decimal(18,2)` | — | `0m` | — |
| `GrossPrice` | `decimal(18,2)` | — | `0m` | — |
| `IsDeleted` | `bit` | — | `false` | — |
| `MarkupPercent` | `decimal(9,4)` | — | `0m` | pontos percentuais: `20` são 20% (CRM052) |
| `Notes` | `nvarchar(4000)` | — | — | — |
| `OpportunityId` | `uniqueidentifier` | — | — | — |
| `RejectedAt` | `datetime2` | — | — | — |
| `RejectedReason` | `nvarchar(1000)` | — | — | — |
| `ReturnToDraftReason` | `nvarchar(1000)` | — | — | histórico do modelo antigo; a operação não existe mais (CRM057) |
| `CancelledAt` | `datetime2` | — | — | quando a empresa retirou a proposta (CRM061); nulo enquanto ela não foi cancelada |
| `CancelReason` | `nvarchar(1000)` | — | — | por que a empresa retirou a proposta (CRM061) |
| `DeleteReason` | `nvarchar(1000)` | — | — | por que a proposta saiu das listas (CRM061); nulo nas linhas removidas antes de o motivo ser obrigatório |
| `RevisionReason` | `nvarchar(1000)` | — | — | por que a versão nova foi aberta (CRM057) |
| `ReturnedToDraftAt` | `datetime2` | — | — | — |
| `RowVersion` | `rowversion` | sim | — | token de concorrência, gerada pelo banco |
| `SentAt` | `datetime2` | — | — | — |
| `ShowInternalCosts` | `bit` | — | `false` | — |
| `ShowItemTotals` | `bit` | — | `true` | — |
| `ShowItemUnitPrices` | `bit` | — | `true` | — |
| `ShowMarkup` | `bit` | — | `false` | — |
| `Status` | `nvarchar(20)` | sim | — | — |
| `Total` | `decimal(18,2)` | — | — | — |
| `TotalCost` | `decimal(18,2)` | — | `0m` | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `ValidUntil` | `datetime2` | — | — | — |
| `Version` | `int` | — | — | — |

Índices:

- (`IsDeleted`) — nome `IX_Proposals_IsDeleted`
- (`OpportunityId`) — nome `IX_Proposals_OpportunityId`
- (`Status`) — nome `IX_Proposals_Status`
- (`OpportunityId`, `Version`) — **único** — nome `UX_Proposals_OpportunityId_Version`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `OpportunityId` | `Opportunity` | sim | `Restrict` |

### `ProposalShareLinks`

Entidade: `BeTre.Leads.Domain.Proposals.Sharing.ProposalShareLink`  
Nome qualificado: `crm.ProposalShareLinks`  
Chave primária: `Id`

> O link pelo qual o cliente vê e decide **uma** versão da proposta (CRM063, Issue #67).
>
> **O token não é guardado.** `TokenHash` é o SHA-256 dele em hexadecimal, pelo mesmo motivo do
> refresh token: quem ler a tabela — um dump, um backup, um log de consulta — não pode sair
> aceitando propostas em nome de clientes. O token cru existe uma vez, na resposta que o cria.
>
> **Não há coluna de IP nem de user-agent.** A Issue pede esse registro *"apenas quando
> juridicamente ou operacionalmente adequado e com retenção definida"* — e não há aqui nem a
> exigência jurídica nem a política de retenção. O que torna a decisão atribuível é o nome e o
> e-mail que a pessoa declara, mais data e versão. Adicionar identificadores de rede depois é
> mudança aditiva, e deve vir junto com a retenção.
>
> `ViewCount`/`LastViewedAt` são contagem e data, e não um registro por acesso: saber que o
> cliente abriu três vezes ontem é útil para quem vai ligar hoje; guardar cada visita seria
> montar um histórico de navegação de alguém que não é usuário do sistema.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ProposalId` | `uniqueidentifier` | sim | — | a versão compartilhada; FK `Restrict` |
| `TokenHash` | `nvarchar(64)` | sim | — | SHA-256 em hex; único e é a chave de busca |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `CreatedByUserId` | `uniqueidentifier` | — | — | quem gerou o link |
| `ExpiresAt` | `datetime2` | sim | — | sempre existe: link eterno é superfície eterna |
| `RevokedAt` | `datetime2` | — | — | revogar não apaga |
| `RevokedReason` | `nvarchar(500)` | — | — | por que o endereço parou de funcionar |
| `ViewCount` | `int` | sim | `0` | — |
| `LastViewedAt` | `datetime2` | — | — | — |
| `Decision` | `nvarchar(20)` | — | — | `Accepted` ou `Rejected` |
| `DecidedAt` | `datetime2` | — | — | — |
| `DecidedByName` | `nvarchar(200)` | — | — | identificação **declarada**, não verificada |
| `DecidedByEmail` | `nvarchar(320)` | — | — | idem |
| `DecisionComment` | `nvarchar(2000)` | — | — | obrigatório na recusa |

### `ProposalVersions`

Entidade: `BeTre.Leads.Domain.Proposals.ProposalVersion`  
Nome qualificado: `crm.ProposalVersions`  
Chave primária: `Id`

> Estrutura que separa **identidade comercial** de **conteúdo versionado** (CRM058/CRM059,
> Issue #61). Durante o rollout ninguém lê dela para operar: a aplicação continua sobre
> `crm.Proposals`, e `LeadsDbContext.SaveChangesAsync` mantém as duas em dia. A remoção da
> estrutura antiga é etapa **Contract** posterior, depois da validação.
>
> **`Id` é o mesmo id da proposta de origem.** Anexos, PDFs arquivados, timeline e auditoria
> apontam para ele; ids novos desligariam cada PDF emitido do documento que ele representa.
> Pelo mesmo motivo itens e seções não foram duplicados — eles referenciam `ProposalId` e
> continuam resolvendo.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária; **o mesmo id da proposta de origem** |
| `ProposalId` | `uniqueidentifier` | sim | — | identidade comercial: a versão 1 da oportunidade |
| `OpportunityId` | `uniqueidentifier` | sim | — | — |
| `VersionNumber` | `int` | sim | — | único e monotônico dentro de `ProposalId` |
| `Status` | `nvarchar(20)` | sim | — | enum como string |
| `AcceptedAt` | `datetime2` | — | — | UTC |
| `AdjustmentAmount` | `decimal(18,2)` | sim | `0m` | — |
| `AdjustmentDescription` | `nvarchar(500)` | — | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Currency` | `nvarchar(3)` | sim | `"BRL"` | — |
| `DeletedAt` | `datetime2` | — | — | — |
| `DerivedFromProposalId` | `uniqueidentifier` | — | — | a versão que originou esta (#60) |
| `DiscountAmount` | `decimal(18,2)` | sim | `0m` | — |
| `DiscountDescription` | `nvarchar(500)` | — | — | — |
| `FinalPrice` | `decimal(18,2)` | sim | `0m` | — |
| `GrossPrice` | `decimal(18,2)` | sim | `0m` | — |
| `IsDeleted` | `bit` | sim | `false` | sem query filter global: a reconciliação conta tudo |
| `MarkupPercent` | `decimal(9,4)` | sim | `0m` | pontos percentuais (CRM052) |
| `Notes` | `nvarchar(4000)` | — | — | — |
| `RejectedAt` | `datetime2` | — | — | — |
| `RejectedReason` | `nvarchar(1000)` | — | — | — |
| `ReturnToDraftReason` | `nvarchar(1000)` | — | — | histórico do modelo antigo |
| `CancelledAt` | `datetime2` | — | — | quando a empresa retirou a proposta (CRM061); nulo enquanto ela não foi cancelada |
| `CancelReason` | `nvarchar(1000)` | — | — | por que a empresa retirou a proposta (CRM061) |
| `DeleteReason` | `nvarchar(1000)` | — | — | por que a proposta saiu das listas (CRM061); nulo nas linhas removidas antes de o motivo ser obrigatório |
| `ReturnedToDraftAt` | `datetime2` | — | — | histórico do modelo antigo |
| `RevisionReason` | `nvarchar(1000)` | — | — | por que a versão foi aberta (#60) |
| `SentAt` | `datetime2` | — | — | — |
| `ShowInternalCosts` | `bit` | sim | `false` | — |
| `ShowItemTotals` | `bit` | sim | `true` | — |
| `ShowItemUnitPrices` | `bit` | sim | `true` | — |
| `ShowMarkup` | `bit` | sim | `false` | — |
| `TotalCost` | `decimal(18,2)` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |
| `ValidUntil` | `datetime2` | — | — | — |

Índices:

- (`OpportunityId`) — nome `IX_ProposalVersions_OpportunityId`
- (`Status`) — nome `IX_ProposalVersions_Status`
- (`ProposalId`, `VersionNumber`) — **único** — nome `UX_ProposalVersions_Proposal_Version`

### `RateCardRates`

Entidade: `BeTre.Leads.Domain.RateCard.RateCardRate`  
Nome qualificado: `crm.RateCardRates`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Currency` | `nvarchar(3)` | sim | `"BRL"` | — |
| `HourlyRate` | `decimal(18,2)` | — | — | — |
| `LaborRoleId` | `uniqueidentifier` | — | — | — |
| `Notes` | `nvarchar(2000)` | — | — | — |
| `ValidFrom` | `datetime2` | — | — | — |
| `ValidTo` | `datetime2` | — | — | — |

Índices:

- (`LaborRoleId`) — nome `IX_RateCardRates_LaborRoleId`
- (`Currency`, `ValidFrom`) — nome `IX_RateCardRates_Currency_ValidFrom`
- (`LaborRoleId`, `ValidFrom`, `ValidTo`) — nome `IX_RateCardRates_LaborRole_Validity`
- **único** (`LaborRoleId`, `Currency`) filtrado por `[ValidTo] IS NULL` — nome
  `UX_RateCardRates_OpenPeriod`. Um papel/moeda tem no máximo uma faixa em aberto. A
  validação de sobreposição lê e depois escreve, e dois cadastros simultâneos do mesmo
  reajuste passavam os dois: com duas faixas vigentes, toda estimativa nova daquele papel
  passa a ser recusada com "há mais de um preço vigente" (CRM051).
- **único** (`LaborRoleId`, `Currency`, `ValidFrom`) — nome `UX_RateCardRates_Start`. Duas
  faixas não começam no mesmo instante para o mesmo papel/moeda (CRM051).

Sobreposição parcial entre dois períodos **fechados** gravados no mesmo instante continua
dependendo da checagem de aplicação: exclusão por intervalo não se expressa como índice
único no SQL Server.

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `LaborRoleId` | `LaborRole` | sim | `Restrict` |

### `RefreshTokens`

Entidade: `BeTre.Leads.Domain.Auth.RefreshToken`  
Nome qualificado: `crm.RefreshTokens`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `ExpiresAt` | `datetime2` | — | — | — |
| `ReplacedByTokenHash` | `nvarchar(128)` | — | — | — |
| `RevokedAt` | `datetime2` | — | — | — |
| `TokenHash` | `nvarchar(128)` | sim | — | — |
| `UserId` | `uniqueidentifier` | — | — | — |

Índices:

- (`TokenHash`) — **único** — nome `UX_RefreshTokens_TokenHash`
- (`UserId`, `ExpiresAt`) — nome `IX_RefreshTokens_User_ExpiresAt`

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `UserId` | `User` | sim | `Cascade` |

### `Roles`

Entidade: `BeTre.Leads.Domain.Auth.Role`  
Nome qualificado: `crm.Roles`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Name` | `nvarchar(40)` | sim | — | — |

Índices:

- (`Name`) — **único** — nome `UX_Roles_Name`

### `ServiceCatalogItems`

Entidade: `BeTre.Leads.Domain.ServiceCatalog.ServiceCatalogItem`  
Nome qualificado: `crm.ServiceCatalogItems`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `Category` | `nvarchar(30)` | sim | — | — |
| `Code` | `nvarchar(40)` | sim | — | — |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `DefaultUnit` | `nvarchar(20)` | sim | — | — |
| `Description` | `nvarchar(2000)` | — | — | — |
| `IsActive` | `bit` | — | `true` | — |
| `Name` | `nvarchar(160)` | sim | — | — |
| `Tags` | `nvarchar(500)` | — | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`Category`) — nome `IX_ServiceCatalogItems_Category`
- (`Code`) — **único** — nome `UX_ServiceCatalogItems_Code`
- (`IsActive`) — nome `IX_ServiceCatalogItems_IsActive`
- (`Category`, `IsActive`) — nome `IX_ServiceCatalogItems_Category_IsActive`

### `TimelineEvents`

Entidade: `BeTre.Leads.Domain.Timeline.TimelineEvent`  
Nome qualificado: `crm.TimelineEvents`  
Chave primária: `Id`

O histórico comercial legível: o que aconteceu com um lead, uma conta, um contato ou um
negócio. Imutável — não há update de fato acontecido. Separada do `AuditLogs`, que responde
outra pergunta (quem alterou o quê, antes e depois, para investigação).

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `ActorUserId` | `uniqueidentifier` | — | — | nulo quando o autor é o sistema |
| `AttachmentId` | `uniqueidentifier` | — | — | FK `SetNull` |
| `Channel` | `nvarchar(40)` | — | — | catálogo `TimelineChannels` |
| `CompanyId` | `uniqueidentifier` | — | — | contexto de roll-up, sem FK |
| `ContactId` | `uniqueidentifier` | — | — | contexto de roll-up, sem FK |
| `CreatedAt` | `datetime2` | sim | `SYSUTCDATETIME()` | — |
| `IsSensitive` | `bit` | sim | — | — |
| `LeadId` | `uniqueidentifier` | — | — | contexto de roll-up, sem FK |
| `MetadataJson` | `nvarchar(4000)` | — | — | — |
| `OccurredAt` | `datetime2` | sim | — | quando o fato aconteceu |
| `OpportunityId` | `uniqueidentifier` | — | — | contexto de roll-up, sem FK |
| `SourceEventId` | `nvarchar(200)` | — | — | chave de idempotência |
| `SubjectId` | `uniqueidentifier` | sim | — | de quem é o fato |
| `SubjectType` | `nvarchar(40)` | sim | — | `TimelineEntityTypes` |
| `Summary` | `nvarchar(4000)` | — | — | — |
| `Title` | `nvarchar(200)` | sim | — | — |
| `Type` | `nvarchar(60)` | sim | — | catálogo `TimelineEventTypes` |

Índices:

- (`SubjectType`, `SubjectId`, `OccurredAt`) — nome `IX_TimelineEvents_Subject_OccurredAt`
- (`CompanyId`, `OccurredAt`) — filtrado `[CompanyId] IS NOT NULL` — nome `IX_TimelineEvents_Company_OccurredAt`
- (`ContactId`, `OccurredAt`) — filtrado `[ContactId] IS NOT NULL` — nome `IX_TimelineEvents_Contact_OccurredAt`
- (`OpportunityId`, `OccurredAt`) — filtrado `[OpportunityId] IS NOT NULL` — nome `IX_TimelineEvents_Opportunity_OccurredAt`
- (`LeadId`, `OccurredAt`) — filtrado `[LeadId] IS NOT NULL` — nome `IX_TimelineEvents_Lead_OccurredAt`
- (`SourceEventId`) — **único**, filtrado `[SourceEventId] IS NOT NULL` — nome `UX_TimelineEvents_SourceEventId`

### `UserRoles`

Entidade: `BeTre.Leads.Domain.Auth.UserRole`  
Nome qualificado: `crm.UserRoles`  
Chave primária: `UserId`, `RoleId`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `UserId` | `uniqueidentifier` | sim | — | chave primária |
| `RoleId` | `uniqueidentifier` | sim | — | chave primária |

Índices:

- (`RoleId`)

Relacionamentos de saída:

| FK | Alvo | Obrigatória | OnDelete |
| --- | --- | :---: | --- |
| `RoleId` | `Role` | sim | `Cascade` |
| `UserId` | `User` | sim | `Cascade` |

### `Users`

Entidade: `BeTre.Leads.Domain.Auth.User`  
Nome qualificado: `crm.Users`  
Chave primária: `Id`

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uniqueidentifier` | sim | — | chave primária |
| `CreatedAt` | `datetime2` | — | `SYSUTCDATETIME()` | — |
| `Email` | `nvarchar(254)` | sim | — | — |
| `IsActive` | `bit` | — | `true` | — |
| `Name` | `nvarchar(120)` | sim | — | — |
| `PasswordHash` | `nvarchar(500)` | sim | — | — |
| `UpdatedAt` | `datetime2` | — | — | — |

Índices:

- (`Email`) — **único** — nome `UX_Users_Email`

### `WhatsAppConversations`

Entidade: `BeTre.Leads.Domain.WhatsApp.WhatsAppConversation`  
Nome qualificado: `crm.WhatsAppConversations`  
Chave primária: `Id`

> Estado do robô de atendimento no WhatsApp. **Os dados parciais (`Name`, `Company`, `Email`,
> `Need`) existem só até virarem um Lead ou até a pessoa recusar**; depois são apagados.
> Fica o telefone, o estado e a referência do Lead criado. Sem política de retenção própria
> ainda: telefone de conversa encerrada precisa entrar nas rotinas de LGPD.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uuid` | sim | — | chave primária |
| `Phone` | `varchar(20)` | sim | — | só dígitos, com DDI; único |
| `State` | `varchar(30)` | sim | — | `AwaitingConsent`, `AskingTopic`, `AskingName`, `AskingCompany`, `AskingEmail`, `AskingNeed`, `HandedOff`, `Closed` |
| `Name` | `varchar(120)` | — | — | parcial; apagado ao concluir ou recusar |
| `Company` | `varchar(120)` | — | — | parcial; apagado ao concluir ou recusar |
| `Email` | `varchar(254)` | — | — | parcial; apagado ao concluir ou recusar |
| `Need` | `varchar(2000)` | — | — | parcial; apagado ao concluir ou recusar |
| `ConsentVersion` | `varchar(40)` | — | — | versão do aviso aceito |
| `ConsentAcceptedAt` | `timestamptz` | — | — | — |
| `LeadId` | `uuid` | — | — | Lead criado; sem FK (referência fraca) |
| `Topic` | `varchar(40)` | — | — | assunto escolhido no botão (`site`, `sistema`, `outro`); apagado ao concluir ou recusar |
| `LastInboundAt` | `timestamptz` | — | — | última mensagem do cliente; abre a janela de 24 h para resposta livre |
| `LastAcknowledgedAt` | `timestamptz` | — | — | último "recebemos" automático depois do encaminhamento (no máximo a cada 12 h) |
| `OptedOutAt` | `timestamptz` | — | — | cliente pediu PARAR depois do encaminhamento; limpo se ele voltar a escrever |
| `CreatedAt` | `timestamptz` | sim | `now() AT TIME ZONE 'utc'` | — |
| `UpdatedAt` | `timestamptz` | sim | `now() AT TIME ZONE 'utc'` | — |

Índices:

- (`Phone`) — **único** — nome `UX_WhatsAppConversations_Phone`
- (`LeadId`) — nome `IX_WhatsAppConversations_LeadId`

### `WhatsAppProcessedMessages`

Entidade: `BeTre.Leads.Domain.WhatsApp.WhatsAppProcessedMessage`  
Nome qualificado: `crm.WhatsAppProcessedMessages`  
Chave primária: `Id`

> Referência externa genérica (canal + id) para não processar duas vezes a mesma mensagem
> reenviada pela Meta. Não guarda texto nem telefone.

| Coluna | Tipo SQL | Obrigatória | Default | Observação |
| --- | --- | :---: | --- | --- |
| `Id` | `uuid` | sim | — | chave primária |
| `ExternalId` | `varchar(200)` | sim | — | id da mensagem no provider; único |
| `ProcessedAt` | `timestamptz` | sim | `now() AT TIME ZONE 'utc'` | — |

Índices:

- (`ExternalId`) — **único** — nome `UX_WhatsAppProcessedMessages_ExternalId`
