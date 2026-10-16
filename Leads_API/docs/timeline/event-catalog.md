# Catálogo de eventos da timeline comercial

> Documento derivado de `src/BeTre.Leads.Domain/Timeline/TimelineEventTypes.cs`. O código é
> a fonte: um tipo que não está na constante não entra no banco, porque
> `TimelineEvent.Create` recusa.

## O que é a timeline, e o que ela não é

| | Timeline | AuditLog |
| --- | --- | --- |
| Pergunta | O que aconteceu com esta conta? | Quem alterou o quê, e como estava antes? |
| Leitor | Quem vai ligar amanhã | Quem investiga, audita ou responde à LGPD |
| Conteúdo | Fato comercial em frase legível | Antes/depois técnico, IP, user-agent, request id |
| Forma | Imutável, sem update | Imutável, com payload técnico |
| Retenção | Histórico do relacionamento | Política de auditoria |

Os dois continuam existindo, e nenhum é read model do outro. A timeline **não** replica
mutação técnica sem valor comercial: `CompanyUpdated` e `ContactUpdated` ficaram
deliberadamente fora dos emitters — corrigir um telefone não é história do cliente, e uma
timeline cheia de "empresa atualizada" ensina o time a rolar a página sem ler.

## Como um fato entra

Pela porta `ITimelineWriter.RecordAsync`, chamada pelo use case dono do fato — no mesmo
boundary transacional em que ele acontece. Cada emissor informa um `SourceEventId`
determinístico; o índice único `UX_TimelineEvents_SourceEventId` garante que reprocessar
não duplica. A garantia é do banco, e não de uma checagem em memória: duas requisições
simultâneas passariam as duas pela checagem.

## Roll-up

Todo evento grava o contexto comercial em que aconteceu (`LeadId`, `CompanyId`,
`ContactId`, `OpportunityId`). A leitura de uma conta com `includeRelated=true` (padrão)
devolve o que aconteceu nela **e** nos contatos e negócios dela; com `false`, só o que
mudou na própria ficha.

O contexto é gravado no momento do fato, e não descoberto na leitura: descobrir depois
faria o passado mudar toda vez que um contato trocasse de empresa.

## Eventos por use case

| Use case | Tipo | `SourceEventId` |
| --- | --- | --- |
| `AdminLeadService.CreateAsync` | `LeadCreated` | `lead-created:{leadId}` |
| `AdminLeadService.AssignOwnerAsync` | `LeadAssigned` | `lead-assigned:{ownerId}:{leadId}` |
| `AdminLeadService.MarkProcessedAsync` | `LeadProcessed` | `lead-processed:{leadId}` |
| `AdminLeadService.DiscardAsync` | `LeadDiscarded` | `lead-discarded:{leadId}` |
| `AdminLeadService.ConvertAsync` | `LeadConverted` | `lead-converted:{leadId}` |
| `CompanyService.CreateAsync` | `CompanyCreated` | `company-created:{companyId}` |
| `CompanyService.ArchiveAsync` | `CompanyArchived` | `company-archived:{momento}:{companyId}` |
| `CompanyService.UnarchiveAsync` | `CompanyUnarchived` | `company-unarchived:{momento}:{companyId}` |
| `ContactService.CreateAsync` | `ContactCreated` | `contact-created:{contactId}` |
| `ContactService.DeleteAsync` | `ContactRemoved` | `contact-removed:{contactId}` |
| `OpportunityService.CreateAsync` | `OpportunityCreated` | `opportunity-created:{id}` |
| `OpportunityService.MoveStageAsync` | `OpportunityStageChanged` | `opportunity-stage:{stageHistoryId}:{id}` |
| `OpportunityService.MarkWonAsync` | `OpportunityWon` | `opportunity-won:{id}` |
| `OpportunityService.MarkLostAsync` | `OpportunityLost` | `opportunity-lost:{id}` |
| `OpportunityService.ReopenAsync` | `OpportunityReopened` | `opportunity-reopened:{momento}:{id}` |
| `ActivityService.CreateAsync` | `ActivityCreated` | `activity-created:{activityId}` |
| `ActivityService.CompleteAsync` | `ActivityCompleted` | `activity-completed:{activityId}` |
| `ActivityService.DeleteAsync` | `ActivityCancelled` | `activity-cancelled:{activityId}` |
| `CommercialRecordService.CreateNoteAsync` | `Note` | `note:{noteId}` |
| `CommercialRecordService.CreateAttachmentMetadataAsync` | `Attachment` | `attachment:{attachmentId}` |
| `ProposalService` (PDF arquivado) | `Proposal` | `proposal-pdf:{proposalId}:{versão}:{origem}` |
| `RelationshipAutomationService` (entrega) | `CommunicationSent` | `communication-delivery:{deliveryId}` |
| `RelationshipAutomationService` (falha definitiva) | `CommunicationFailed` | `communication-delivery:{deliveryId}` |
| `POST /opportunities/{id}/timeline-events` | tipo escolhido pela pessoa | — |

Estimativas e propostas conectam os eventos delas nas Epics respectivas (E09 e E10), para
não acoplar tudo numa Issue só. Comunicação conectou em `Leads_API#75`.

### Comunicação: o que entra e o que não entra

Os dois eventos de comunicação compartilham o `SourceEventId`, derivado do id do envio. É
isso que faz a falha definitiva de uma tentativa e a entrega do retry não virarem dois
eventos: o índice único da timeline recusa o segundo.

| Situação | Vai para a timeline? | Por quê |
| --- | :---: | --- |
| Entregue | sim | é o fato comercial: mandamos algo para esta pessoa |
| Falha definitiva | sim | o cliente não recebeu o que achamos que mandamos, e alguém precisa saber |
| Falha transitória | **não** | se resolve na próxima tentativa; registrar cada uma faria a história virar log de SMTP |
| `Skipped` por opt-out, template inativo, sem endereço | **não** | decisão técnica correta, registrada no histórico de envio; aqui viraria uma linha por aniversário dizendo que nada aconteceu |

O evento carrega canal, finalidade, código do template, número da revisão, status e o
`deliveryId` — e **nenhum trecho da mensagem**. Quem precisa do conteúdo vai ao histórico de
envio, que exige `communication-automations.read`. A timeline é o que a pessoa que vai ligar
amanhã lê, e ela precisa saber **que** mandamos, não **o quê**.

## Registro manual

Só os tipos de `TimelineEventTypes.ManualEntry` podem ser escritos por uma pessoa:
`Contact`, `Message`, `Meeting`, `MeetingMinutes`, `Proposal`, `Attachment`, `Note`,
`StageChange` e `Other`.

`OpportunityWon` escrito à mão criaria duas verdades sobre o mesmo negócio — uma na
timeline, outra no registro — e quem lê não teria como saber qual é a boa.

## O que não vai para a timeline

- Mensagem, IP e user-agent do lead. São dados de captura, ficam atrás de
  `leads.read-sensitive` no próprio lead, e cada leitura deles é auditada. Repeti-los aqui
  os colocaria em qualquer tela que mostre o histórico.
- Texto da nota. A nota tem tela e permissão próprias; copiar o conteúdo criaria uma
  segunda cópia com outra regra de acesso.
- Antes/depois de cada edição. Isso é auditoria.
