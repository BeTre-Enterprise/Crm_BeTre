# Mapa de compatibilidade de dados — origem → destino

Companheiro do [inventário do schema](schema-inventory.md). Enquanto o inventário responde
"o que existe hoje", este documento responde **"para onde cada dado vai"** nas mudanças
estruturais previstas pelo backlog de evolução do CRM.

Regra que governa o documento inteiro
([ADR-0008](../architecture/adr-0008-evolucao-de-dados-e-preservacao-de-producao.md)):
**nenhuma coluna com dado é descartada silenciosamente.** Toda coluna do inventário
aparece aqui com um destino, ou com uma justificativa explícita de permanência.

Nada neste documento é executado contra a produção. Ele descreve o plano que as Issues de
migration implementam e testam localmente.

## Legenda de estratégia

| Sigla | Significado |
| --- | --- |
| **E** | Expand — estrutura nova, aditiva, sem tornar nada obrigatório |
| **B** | Backfill — popular o novo a partir do legado, idempotente e re-executável |
| **V** | Validate — reconciliação mensurável antes de endurecer |
| **C** | Contract — tornar obrigatório / criar unique / remover legado |

---

## 1. Origem comercial — `Leads.Source` (`Leads_API#27`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Leads.Source` `nvarchar(60)` (texto livre) | Tabela `CommercialSources` (`Id`, `Name`, `IsActive`, `SortOrder`) + `Leads.SourceId` `uniqueidentifier` nullable | E → B → V → (C adiado) |

**Backfill:** para cada valor distinto e não vazio de `Leads.Source` (comparação
case-insensitive e com trim), criar um `CommercialSource` e preencher `Leads.SourceId`.
Valores nulos/vazios permanecem nulos — não inventamos uma origem "Desconhecida" que
pareceria dado real.

**A coluna `Source` permanece** durante toda a janela de coexistência. Ela é a evidência
do texto original capturado no formulário público e o `CommercialSources.Name` pode ser
renomeado depois. A remoção só entra em uma Issue posterior, com o frontend já lendo
`SourceId`.

**Reconciliação:**
- `COUNT(DISTINCT LOWER(TRIM(Source)))` sobre `Source IS NOT NULL AND Source <> ''` = `COUNT(*)` em `CommercialSources`;
- `COUNT(*)` de leads com `Source` preenchida = `COUNT(*)` de leads com `SourceId` preenchido;
- nenhum `SourceId` órfão.

---

## 2. Motivos de perda e desqualificação (`Leads_API#28`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Leads.DiscardReason` `nvarchar(max)` | `DisqualificationReasons` + `Leads.DisqualificationReasonId` nullable; texto livre preservado em `Leads.DiscardReason` | E → B parcial → (C não previsto) |
| `Opportunities.LostReason` `nvarchar(500)` | `LossReasons` + `Opportunities.LossReasonId` nullable; texto livre preservado | E → B parcial → (C não previsto) |

**Backfill parcial e deliberado:** texto livre histórico **não** é convertido
automaticamente em motivo catalogado por heurística de string — isso fabricaria dado
comercial. O backfill cria o catálogo com os motivos definidos pelo negócio e, quando
houver correspondência exata (após normalização) com um valor histórico frequente, associa;
o restante permanece apenas como texto livre.

**As duas colunas de texto permanecem indefinidamente.** Elas são o motivo real registrado
por quem estava na negociação; o catálogo é uma camada de classificação por cima.

**Reconciliação:** nenhuma linha perde o texto original; `COUNT(*)` de linhas com texto
antes = depois.

---

## 3. Identidade normalizada para deduplicação (`Leads_API#30`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Leads.Email`, `Leads.Phone` | `Leads.NormalizedEmail`, `Leads.NormalizedPhone` (colunas novas) + índices **não únicos** | E → B → V |
| `Contacts.Email`, `Contacts.Phone`, `Contacts.WhatsApp` | colunas normalizadas equivalentes | E → B → V |
| `Companies.Cnpj`, `Companies.Name` | `Companies.NormalizedCnpj`, `Companies.NormalizedName` | E → B → V |

A normalização usa `DuplicateNormalizer`, que já existe no `Domain` — não se cria uma
segunda regra de normalização.

**Nenhuma unique constraint nova é criada neste passo.** A ordem obrigatória é:

1. criar colunas + índices não únicos (E);
2. backfill (B);
3. **medir colisões reais** — quantos leads/contatos/empresas passam a colidir (V);
4. resolver colisões por merge/dedupe, que é processo de negócio (E05), não descarte;
5. só então avaliar unique constraint, em Issue própria.

Constraints já existentes e **preservadas como estão**: `Companies.Cnpj` único filtrado por
`[Cnpj] IS NOT NULL AND [IsDeleted] = 0`, e `Contacts (CompanyId, Email)` único filtrado
por `[Email] IS NOT NULL AND [IsDeleted] = 0`.

**Reconciliação:** toda linha com origem preenchida tem normalizada preenchida; a
normalizada é determinística (reexecutar o backfill não muda nada).

---

## 4. Concorrência otimista em `Leads` e `Activities` (`Leads_API#31`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| — (não existe) | `Leads.RowVersion`, `Activities.RowVersion` (`rowversion`) | E |

`rowversion` é preenchida pelo próprio SQL Server em toda linha existente na criação da
coluna; não há backfill nem risco de perda. As demais 5 tabelas com `RowVersion`
(`Companies`, `Contacts`, `Opportunities`, `Estimates`, `Proposals`) permanecem inalteradas.

---

## 5. Termos comerciais da oportunidade (`Leads_API#41`, `#42`, `#59`)

Esta é a transformação de maior risco de perda de valor comercial histórico.

| Origem | Destino | Estratégia | Situação |
| --- | --- | --- | --- |
| `Opportunities.ExpectedValue` `decimal(18,2)` nullable | `crm.OpportunityTerms` (natureza, valor, moeda, frequência, duração) | E → B → V → (C adiado) | E e B feitos (`CRM042`, `CRM043`) |
| `Opportunities.RevenueRecurrence` `nvarchar(20)` obrigatória | mesma tabela, como `Nature` + `Frequency` | E → B → V → (C adiado) | E e B feitos (`CRM042`, `CRM043`) |
| `Opportunities.Probability` `decimal(5,4)` | permanece; passa a alimentar forecast ponderado | permanece | — |

**Backfill (`CRM043`):** a semântica atual de `ExpectedValue` depende de
`RevenueRecurrence`, e a tradução só acontece onde o par é inequívoco — **sem recalcular**
MRR/ARR/TCV a partir de premissas novas sobre dados históricos:

- `OneTime` com valor positivo → termo `OneTime` de mesmo valor;
- `Monthly`, `Quarterly`, `SemiAnnual` e `Annual` com valor positivo → termo `Recurring`
  na mesma frequência e **indeterminado**, porque é o que o modelo anterior dizia: uma
  recorrência sem fim registrado. Inventar ciclos ou data seria inventar contrato;
- `Daily` e `Weekly` → **não convertidos**. O modelo novo mede período em meses, e a
  conversão exigiria escolher 30, 30,44 ou dias úteis — três respostas para o mesmo
  contrato;
- valor nulo, zero ou negativo → **não convertido**: zero seria receita zero, que é outra
  coisa.

Cada termo convertido carrega a trilha na própria `Description` (`Migrado de
ExpectedValue…`), e o `Id` é derivado do id da oportunidade — rodar o backfill de novo não
duplica, e o `Down` remove apenas o que o `Up` escreveu, deixando em paz o que a operação
criar depois.

**As duas colunas legadas permanecem** durante a janela; MRR/ARR/TCV (`#42`) são derivados
da estrutura nova, e o board/analytics passam a consumi-la. A remoção é Issue separada,
posterior ao frontend (`Leads_Web#19`).

**Reconciliação (crítica):** antes e depois do backfill, comparar:
- `COUNT(*)` e `SUM(ExpectedValue)` das oportunidades — que **não mudam**, porque o backfill
  só acrescenta linhas em outra tabela;
- `SUM(Amount)` dos termos convertidos = `SUM(ExpectedValue)` das oportunidades **elegíveis**
  (valor positivo e recorrência conversível) — a igualdade é sobre as elegíveis, não sobre
  todas: os casos ambíguos são pendências explícitas, não perdas;
- a lista, linha a linha, das oportunidades sem termo e o motivo de cada uma. Essa lista é o
  que precisa estar vazia — ou decidida — antes do contract das colunas legadas.

---

## 6. Stakeholders da oportunidade (`Leads_API#43`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Opportunities.PrimaryContactId` nullable, FK `Restrict` | `OpportunityStakeholders` (`OpportunityId`, `ContactId`, papel, `IsPrimary`) | E → B → V |

**Backfill:** cada oportunidade com `PrimaryContactId` gera um stakeholder com
`IsPrimary = 1`. `PrimaryContactId` **permanece** como projeção do stakeholder primário
enquanto o frontend não migrar; a fonte de verdade passa a ser a tabela nova.

**Reconciliação:** `COUNT(*)` de oportunidades com `PrimaryContactId` = `COUNT(*)` de
stakeholders primários; nenhum stakeholder órfão.

---

## 7. Aging de etapa (`Leads_API#44`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `OpportunityStageHistory` (já existe: `FromStageId`, `ToStageId`, `ChangedAt`, `ChangedByUserId`, `Reason`) | `Opportunities.StageEnteredAt` (coluna derivada, nova) | E → B |

**Backfill:** `StageEnteredAt` = `MAX(ChangedAt)` do histórico para a etapa atual; se a
oportunidade nunca mudou de etapa, `CreatedAt`. Nenhuma linha de histórico é alterada ou
removida — o histórico é a fonte, a coluna é cache de leitura.

---

## 8. Etapas do pipeline — constraint de ordenação (`Leads_API#46`)

`OpportunityStages` tem hoje **unique index em `SortOrder` isolado**. Isso impede
reordenação por swap sem colisão intermediária e é um risco operacional real, não teórico.

| Origem | Destino | Estratégia |
| --- | --- | --- |
| unique `(SortOrder)` | reordenação transacional que respeita a constraint, ou substituição por unicidade deferida/estratégia de renumeração | E/C na Issue |

Registrado aqui porque o inventário torna o problema visível antes de a Issue começar.
Nenhuma etapa com oportunidades associadas pode ser removida — `Opportunities.StageId` é
FK obrigatória com `Restrict`, e isso permanece.

---

## 9. Timeline comercial cross-entity (`Leads_API#37`, `#81`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `OpportunityTimelineEvents` (`OpportunityId`, `Type`, `Title`, `Description`, `OccurredAt`, `AuthorUserId`, `Channel`, `AttachmentId`, `MetadataJson`) | modelo cross-entity com `EntityType` + `EntityId` | E → B → V → (C adiado) |

**Backfill:** cada linha vira um fato com `EntityType = 'Opportunity'` e
`EntityId = OpportunityId`. Todos os campos existentes têm destino direto; nenhum é
descartado. `AttachmentId` continua apontando para `AttachmentMetadata`.

**A tabela legada permanece** até a validação; leitura passa a usar a estrutura nova.

**Reconciliação:** `COUNT(*)` idêntico; `MIN`/`MAX` de `OccurredAt` idênticos; amostragem
de conteúdo textual idêntica.

---

## 10. Proposta versionada (`Leads_API#60`, `#61`, `#62`)

Hoje `Proposals` já carrega `Version int` e unique `(OpportunityId, Version)` — ou seja,
**cada linha de `Proposals` já é, na prática, uma versão**. Isso torna a migração
tratável, e o mapa abaixo reflete essa realidade em vez de assumir um modelo do zero.

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Proposals` (linha) | `ProposalVersions` (linha), agrupadas por `OpportunityId` sob uma `Proposals` (agregado) nova | E → B → V → (C adiado) |
| `Proposals.Version` | `ProposalVersions.VersionNumber` | B direto |
| `Proposals.Status`, `SentAt`, `AcceptedAt`, `RejectedAt`, `RejectedReason`, `ReturnedToDraftAt`, `ReturnToDraftReason` | lifecycle da versão (`#63`) | B direto |
| `Proposals.GrossPrice`, `DiscountAmount`, `DiscountDescription`, `AdjustmentAmount`, `AdjustmentDescription`, `MarkupPercent`, `TotalCost`, `Total`, `FinalPrice`, `Currency` | condições comerciais da versão, **imutáveis** (`#62`) | B direto |
| `Proposals.ShowInternalCosts`, `ShowItemTotals`, `ShowItemUnitPrices`, `ShowMarkup` | opções de apresentação da versão | B direto |
| `Proposals.ValidUntil`, `Notes` | versão | B direto |
| `ProposalItems` (`ProposalId` → `Proposal`) | itens da versão (`ProposalVersionId`) | E → B |
| `ProposalSections` (`ProposalId`, unique `(ProposalId, SortOrder)`) | seções da versão | E → B |
| `AttachmentMetadata` com `EntityType = 'Proposal'` e `EntityId` = id da proposta atual | re-apontar para a `ProposalVersion` correspondente ([ADR-0005](../architecture/adr-0005-arquivos-e-documentos.md)) | E → B → V |

**Ponto crítico:** o PDF histórico de cada proposta precisa continuar acessível e
associado à versão correta. Reconciliação de documentos é obrigatória e não se limita a
contagem de linhas:

- todo `AttachmentMetadata` de proposta tem `ProposalVersionId` resolvido;
- o `StorageKey` de cada anexo continua existindo no storage;
- `COUNT(*)` de anexos de proposta antes = depois.

**Reconciliação de dados:** `COUNT(*)` de `Proposals` antes = `COUNT(*)` de
`ProposalVersions` depois; `SUM(FinalPrice)` idêntico; para cada `OpportunityId`, o
conjunto de `Version` é preservado sem lacuna nem renumeração.

---

## 11. Acordo comercial aceito (`Leads_API#66`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Proposals` com `Status` aceito e `AcceptedAt` não nulo | `CommercialAgreements` — snapshot imutável da condição aceita | E → B → V |

**Backfill:** cada proposta historicamente aceita gera um acordo com os valores
**congelados no momento do aceite**, copiados da linha, e não recalculados. Reconciliação:
`COUNT(*)` de propostas aceitas = `COUNT(*)` de acordos; soma de valores idêntica.

---

## 12. Estimativas — snapshot e ordenação (`Leads_API#57`, `#58`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `EstimateLines.HourlyRateSnapshot` | mantido; complementado por snapshot de nome do papel e moeda | E → B |
| `EstimateLines` sem coluna de ordem | `EstimateLines.SortOrder` `int` | E → B |
| `EstimateAssumptions`, `EstimateOutOfScope` sem ordem | `SortOrder` equivalente, se a Issue exigir | E → B |

**Backfill de `SortOrder`:** a ordem atual é indeterminada no banco (não há coluna). O
backfill atribui ordem estável por um critério determinístico e documentado (`Id`), o que
**não reconstrói** uma ordem que nunca foi persistida — apenas garante estabilidade a
partir de agora. Isso é declarado explicitamente para não parecer recuperação de
informação que não existe.

`LaborRoleId` em `EstimateLines` é FK **obrigatória** com `Restrict` — papéis de trabalho
usados em estimativas não podem ser excluídos, apenas inativados (`#54`).

---

## 13. Rate Card temporal (`Leads_API#55`)

`RateCardRates` já é temporal (`ValidFrom`, `ValidTo`, `Currency`, `HourlyRate`,
`LaborRoleId`). A Issue consolida a política de histórico; **nenhuma linha existente é
alterada ou removida**, porque cada linha é evidência do preço vigente em um período e é
referenciada indiretamente pelos snapshots de estimativa.

---

## 14. Comunicação e relacionamento (`Leads_API#70`–`#75`)

Todas as estruturas são **novas**; não há origem legada e portanto não há backfill:

| Estrutura nova | Issue |
| --- | --- |
| `ImportantDates` (com minimização de dados pessoais) | `#70` |
| `CommunicationPreferences` (finalidade, opt-out, blacklist) | `#71` |
| Templates de comunicação versionáveis | `#73` |
| Registro de mensagens/histórico + vínculo com a timeline | `#74`, `#75` |

O único ponto de contato com dado existente é a timeline (item 9) e `Contacts.Email` /
`Contacts.AdditionalEmailsJson` como destino de envio — ambos apenas lidos.

---

## 14-A. Ciclo de vida das atividades (`Leads_API#47`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Activities.DueAt`, `Activities.OccurredAt` | `Activities.StartAt` (coluna derivada, nova) | E → B |
| `Activities.Status` (`Open`, `Done`) | os mesmos dois valores, mais `InProgress` e `Cancelled` | E (só amplia o domínio) |
| `Activities.Type` (6 valores) | os mesmos, mais `WhatsApp`, `FollowUp`, `Reminder`, `Appointment` | E (só amplia o domínio) |
| — | `Priority`, `Outcome`, `OutcomeNotes`, `CompletedByUserId`, `CancelledAt`, `CancellationReason`, `EndAt`, `IsAllDay`, `TimeZoneId`, `CustomLabel`, `Recurrence`, `RecurrenceInterval`, `RecurrenceUntil`, `SeriesId`, `SeriesSequence` | E |

**Backfill (CRM048):** `StartAt` = `COALESCE(OccurredAt, DueAt)`, restrito a
`WHERE StartAt IS NULL` — idempotente e reversível. Atividade sem nenhuma das duas datas
fica sem início; derivá-lo de `CreatedAt` faria o cadastro de uma anotação parecer um
compromisso marcado. As atividades com soft delete são convertidas junto: restauradas, elas
precisam voltar iguais às demais.

**Nenhum valor legado é reescrito.** A Issue permitia renomear os status para
`Planned`/`Completed`; não foi feito. O ganho seria cosmético e o custo é reescrever todas
as linhas de produção, quebrar o contrato com o Web e manter um mapa de tradução para
sempre. O que faltava de verdade — distinguir "começou" de "não começou", e "cancelada" de
"apagada" — os dois valores novos resolvem sem tocar em nada do que já existe.

**`TimeZoneId` fica nulo nas linhas existentes.** Nulo significa "fuso padrão da operação",
que é exatamente o que o sistema sempre assumiu para elas. Carimbar `America/Sao_Paulo`
afirmaria um dado que ninguém registrou.

**Unique index sobre tabela com dados — a exceção justificada.** A seção 3 exige medir
colisões antes de criar unicidade sobre tabela povoada.
`UX_Activities_SeriesId_SeriesSequence` é filtrado por `[SeriesId] IS NOT NULL`, e `SeriesId`
nasce nesta mesma migration como nullable sem default: toda linha anterior tem `NULL` ali e
é excluída do índice. Não há colisão possível a medir — a unicidade só passa a valer para
linhas que ainda não existem. O guard-rail
(`MigrationGuardrailTests.Migrations_novas_nao_criam_unique_constraint_sobre_tabela_existente_sem_declarar_contract`)
reconhece exatamente esse formato e nenhum outro.

**Contract:** não há. `OccurredAt` e `DueAt` permanecem sendo a verdade do registro; `StartAt`
é derivado delas e conviverá indefinidamente.

**Reconciliação:** conferir `StartAt` preenchido onde havia `OccurredAt`/`DueAt` elegíveis.

---

## 14-B. Política de notificações (`Leads_API#49`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| unique `(UserId, Type, RelatedEntityType, RelatedEntityId)` filtrado | índice de busca (sem unicidade) + unique `(UserId, DedupeKey)` filtrado | E → B |
| — | `Notifications.Category`, `Severity`, `ActionUrl`, `DedupeKey`, `ResolvedAt`, `ExpiresAt` | E |
| — | `crm.NotificationPreferences` (tabela nova) | E |

**O defeito que a troca de índice corrige.** A unicidade antiga significava *"avise uma vez e
nunca mais"*: uma atividade esquecida há um mês era avisada apenas no primeiro dia, e o
índice impedia qualquer aviso posterior para sempre. A unicidade nova é por `DedupeKey`, que
carrega o balde de tempo da regra — a mesma causa colide dentro da janela e deixa de colidir
na seguinte.

**Backfill (CRM050):** `DedupeKey = 'legacy:' + Id`. Derivá-la de `(tipo, entidade)` — a
semântica antiga — parecia mais fiel e era perigoso: a unicidade antiga era *filtrada*, só
valia onde `RelatedEntityType` e `RelatedEntityId` não eram nulos, então as linhas sem
entidade relacionada podiam colidir entre si e a migration falharia na primeira base que
tivesse duas. `Id` é a chave primária, portanto a chave legada é **provadamente** única. A
consequência — um aviso antigo não bloquear o aviso de hoje sobre a mesma causa — é o
comportamento novo, não um efeito colateral.

`Category`, `Severity` e `ActionUrl` são derivados do `Type`. O que o catálogo não reconhece
permanece no default da coluna (`Assignment`/`Info`): chutar `Critical` para um tipo
desconhecido faria um aviso antigo saltar para o topo do sino de todo mundo no dia do deploy.

**`crm.NotificationPreferences` nasce vazia de propósito.** Ausência de linha significa "use
o padrão do catálogo", nunca "desligado" — semear a tabela com o padrão de hoje o congelaria
para sempre, e um padrão novo deixaria de alcançar quem nunca opinou.

**Unique index sobre tabela com dados.** `UX_Notifications_User_DedupeKey` é filtrado por
`[DedupeKey] IS NOT NULL`, e `DedupeKey` nasce na mesma migration como nullable sem default:
toda linha anterior tem `NULL` e é excluída do índice. É o mesmo formato reconhecido pelo
guard-rail na seção 14-A, e nenhum outro.

**Contract:** não há. Nenhuma coluna é removida por esta Issue; o índice antigo permanece,
apenas sem unicidade.

**Reconciliação:** conferir `DedupeKey` preenchido e ausência de colisão no unique novo.

**Catálogo e política:** `docs/commercial/notification-catalog.md`.

---

## 15. Gestão de usuários (`Leads_API#50`)

| Origem | Destino | Estratégia |
| --- | --- | --- |
| `Users` (`Id`, `Name`, `Email` único, `PasswordHash`, `IsActive`, `CreatedAt`, `UpdatedAt`) | acréscimo de lifecycle/provisioning e histórico de acesso | E → B |

`IsActive` permanece como está; nenhum usuário é removido. Histórico de acesso é estrutura
nova. `Roles` (`Id`, `Name` único) e `UserRoles` permanecem — a matriz de capabilities
(`#21`) é derivada de papel em código, **não** uma nova tabela, salvo decisão explícita na
própria Issue.

---

## 16. Colunas sem destino (permanecem por decisão)

Estas colunas **não** são alteradas por nenhuma Issue prevista. Estão listadas para que a
ausência de destino seja uma decisão registrada, e não um esquecimento:

| Coluna | Por que permanece |
| --- | --- |
| `Leads.CaptchaProvider`, `CaptchaScore`, `SpamScore` | Evidência antifraude da captura pública; sem consumidor novo, sem motivo para remover |
| `Leads.ClientIp`, `ClientUserAgent` | Evidência de origem da submissão; retenção tratada por LGPD (`Lgpd`), não por remodelagem |
| `Leads.PagePath`, `PageReferrer`, `Utm*` (5 colunas) | Atribuição de marketing histórica; consumida por analytics (`#69`) como está |
| `Leads.Lang`, `Subject`, `Service`, `Company` (texto) | Campos do formulário público, preservados como capturados |
| `Leads.ConvertedCompanyId`, `ConvertedContactId`, `ConvertedOpportunityId` | Rastro de conversão; `#35`/`#36` os consomem, não os substituem |
| `Leads.QualifiedAt`, `QualifiedByUserId` | Histórico de qualificação |
| `AuditLogs.*` (14 colunas) | `#23` evolui cobertura e redaction; o schema atual é adequado |
| `Notifications` unique `(UserId, Type, RelatedEntityType, RelatedEntityId)` filtrado | Já implementa deduplicação; `#49` constrói sobre ela |
| `Notes`, `AttachmentMetadata` (`EntityType` + `EntityId` polimórficos) | Padrão intencional de vínculo genérico; preservado |
| `PricingTemplates.*` | Sem mudança estrutural prevista |
| `ServiceCatalogItems.*`, `LaborRoles.*` | `#53`/`#54` mudam lifecycle, não schema de identidade |
| `AuthLoginLockouts.*`, `RefreshTokens.*` | Segurança; `#26` revisa política, não estrutura |

---

## 17. Critérios gerais de reconciliação

Toda Issue de migration estrutural precisa registrar, antes do merge:

1. **Contagem** — linhas na origem = linhas no destino (ou a diferença explicada).
2. **Soma** — para colunas monetárias e de horas, a soma total e por status precisa bater.
3. **Integridade referencial** — nenhuma FK nova órfã; nenhuma FK existente quebrada.
4. **Documentos** — todo anexo/PDF referenciado continua resolvível no storage
   ([ADR-0005](../architecture/adr-0005-arquivos-e-documentos.md)).
5. **Idempotência** — reexecutar o backfill não altera o resultado.
6. **Nulos** — antes de qualquer `Contract`, zero nulos na coluna que se tornará obrigatória.

As consultas concretas de reconciliação são escritas na Issue que faz a migration e
executadas **contra cópia restaurada em ambiente isolado** (`Leads_API#20`), nunca contra a
produção.
