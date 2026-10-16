# Integridade referencial, concorrência e índices críticos

Documento normativo da Issue `Leads_API#31`. Responde três perguntas que o
[inventário de schema](schema-inventory.md) descreve mas não justifica:

1. **quando uma FK pode apagar em cascata**;
2. **quais agregados carregam token de concorrência** e por quê;
3. **qual índice existe para sustentar uma consulta real** (e não por precaução).

O par de decisão é a [ADR-0008](../architecture/adr-0008-evolucao-de-dados-e-preservacao-de-producao.md)
(dados reais em produção) e a [matriz de lifecycle](lifecycle-matrix.md) (o que pode ser
apagado de verdade).

---

## 1. Cascata só dentro do aggregate

**Regra:** `DeleteBehavior.Cascade` é permitido **apenas** quando a linha filha não tem
significado fora da raiz — isto é, quando ela faz parte do mesmo aggregate. Para tudo o
mais a FK é `Restrict`: o banco recusa o `DELETE` do pai enquanto houver filho.

O motivo é que uma cascata é uma **arma carregada**. Ela não dispara enquanto ninguém
chamar `Remove` na tabela pai, e dispara em silêncio no dia em que alguém chamar — sem
erro, sem log, sem revisão. A matriz de lifecycle diz que `Company` não tem hard delete
hoje; a cascata que existia embaixo dela não sabia disso.

### Cascatas mantidas (internas ao aggregate)

| Filho | Raiz | Por quê |
| --- | --- | --- |
| `EstimateLine`, `EstimateAssumption`, `EstimateOutOfScope` | `Estimate` | Linha de estimativa não existe sem a estimativa |
| `ProposalItem`, `ProposalSection` | `Proposal` | Item de proposta não existe sem a proposta |
| `OpportunityStageHistory`, `OpportunityTimelineEvent` | `Opportunity` | Histórico interno do próprio aggregate |
| `UserRole`, `RefreshToken` | `User` | Vínculo e sessão não sobrevivem ao usuário |
| `Notification` | `User` | Notificação de usuário apagado não tem para quem ser exibida |
| `CommunicationTemplateRevision` | `CommunicationTemplate` | Conteúdo interno do template; hoje ninguém de fora aponta para a revisão. Quando o histórico de envio passar a referenciá-la, esta linha sai |

Essa lista está no código, em `CascadeSafetyTests.AggregateInternal`. Acrescentar uma
cascata nova exige acrescentar a linha lá **e** aqui.

### Cascatas removidas em `CRM038`

Cinco FKs apagavam histórico comercial de agregados que a matriz de lifecycle protege:

| FK | Antes | Agora | O que a cascata destruiria |
| --- | --- | --- | --- |
| `Contacts.CompanyId` → `Companies` | `Cascade` | `Restrict` | Todos os contatos da empresa |
| `Opportunities.CompanyId` → `Companies` | `Cascade` | `Restrict` | Pipeline inteiro da empresa, e em cadeia estimativas e propostas |
| `Estimates.OpportunityId` → `Opportunities` | `Cascade` | `Restrict` | Estimativas com valor fechado |
| `Proposals.OpportunityId` → `Opportunities` | `Cascade` | `Restrict` | Propostas enviadas e aceitas, com PDF |
| `RateCardRates.LaborRoleId` → `LaborRoles` | `Cascade` | `Restrict` | Tabela de preço vigente e histórica do papel |

`Estimates` e `Proposals` não estavam na análise original da Issue: foram encontradas pelo
próprio teste de guarda ao ser escrito.

**Consequência operacional:** apagar uma empresa que ainda tem contato ou oportunidade
agora falha com erro `547` do SQL Server em vez de silenciosamente levar o histórico
junto. Esse é o comportamento pretendido — a via correta para tirar uma empresa de
circulação é arquivar/soft delete, conforme a matriz de lifecycle.

### Cascatas removidas em `CRM071`

As tabelas novas de datas importantes e preferências de comunicação nasceram com
`Cascade` para o dono, e o mesmo teste de guarda recusou as três antes do merge:

| FK | Antes | Agora | O que a cascata destruiria |
| --- | --- | --- | --- |
| `ImportantDates.ContactId` → `Contacts` | `Cascade` | `Restrict` | A data que alguém um dia informou |
| `ImportantDates.CompanyId` → `Companies` | `Cascade` | `Restrict` | A mesma data, pelo lado da empresa |
| `CommunicationPreferences.ContactId` → `Contacts` | `Cascade` | `Restrict` | O opt-out — e um opt-out apagado é uma pessoa de volta na lista de disparo |

O caso da preferência é o mais direto: [`communication-preferences.md`](../communication-preferences.md)
diz que o estado não sai nem na anonimização LGPD, porque um "não me mande" que expira
não é um "não me mande". Uma FK em cascata seria a porta que anula essa frase — bastaria
apagar o contato. Contato e empresa usam soft delete, então `Restrict` não recusa nenhum
fluxo existente; recusa o fluxo que ninguém escreveu ainda.

### Como a regra é verificada

| Teste | Onde | O que prova |
| --- | --- | --- |
| `CascadeSafetyTests` | modelo EF, sem banco | Nenhuma FK `Cascade` aponta para aggregate que a matriz protege |
| `SafeCascadeMigrationTests.Fks_criticas_deixam_de_apagar_em_cascata` | SQL Server real | As cinco FKs estão como `NO ACTION` em `sys.foreign_keys` |
| `SafeCascadeMigrationTests.Apagar_empresa_com_historico_e_recusado_pelo_banco` | SQL Server real | O `DELETE` falha e contato/oportunidade continuam lá |

O primeiro roda sempre; os dois últimos exigem `MIGRATION_TESTS_SQLSERVER`, porque o
provider in-memory da suíte de integração não tem chave estrangeira e deixaria uma
cascata perigosa passar despercebida.

---

## 2. Query filter de soft delete

As 8 entidades com par `IsDeleted`/`DeletedAt` — `Activity`, `Company`, `Contact`,
`Estimate`, `Lead`, `Note`, `Opportunity`, `Proposal` — têm
`HasQueryFilter(x => !x.IsDeleted)`. Consulta que precise enxergar registro excluído usa
`IgnoreQueryFilters()` de forma explícita e localizada.

`CascadeSafetyTests` falha se uma entidade ganhar `IsDeleted` sem o filtro: sem ele, o
soft delete some da tela de um lugar e continua aparecendo em outro.

---

## 3. Token de concorrência (`RowVersion`)

**Regra:** toda entidade que o usuário edita em formulário de detalhe carrega
`RowVersion` (`rowversion`, gerada pelo banco). Sem ela, dois usuários que abriram o mesmo
registro salvam por cima um do outro — o último a clicar vence e o primeiro nunca sabe.

| Aggregate | Desde |
| --- | --- |
| `Company`, `Contact`, `Opportunity`, `Estimate`, `Proposal` | Issue #19 |
| `Activity`, `Lead` | `CRM038` (Issue #31) |

`Activity` e `Lead` estavam de fora e são exatamente as duas telas com mais edição
simultânea: a agenda do dia e a triagem de leads.

O contrato de erro é o mesmo já exposto pela API (ADR-0006): `409 Conflict` com
`code = concurrency_conflict`. O cliente envia de volta o `rowVersion` que recebeu;
`ConcurrencyGuard.EnsureMatches` compara antes da escrita, e o `UnitOfWork` traduz a
`DbUpdateConcurrencyException` do EF para o mesmo conflito quando a corrida acontece
entre a leitura e o commit.

`rowVersion` é **opcional** na requisição: cliente que não o envia mantém o
comportamento anterior (last-write-wins). Isso é o que permite a migração ser compatível —
o frontend passa a enviá-lo quando a Issue de Web correspondente estiver pronta, sem
quebrar nenhum cliente existente no intervalo.

`CascadeSafetyTests` falha se um desses sete aggregates perder o token.

---

## 4. Índices críticos

Nenhum índice novo foi criado nesta Issue, e isso é uma decisão, não uma omissão.

`RowVersion` **não é indexável de forma útil**: ela muda a cada escrita, nunca aparece em
`WHERE` sem a PK junto, e um índice sobre ela só criaria custo de manutenção em toda
atualização.

As FKs que passaram de `Cascade` para `Restrict` **já têm índice** na coluna filha
(`IX_Contacts_CompanyId`, `IX_Opportunities_CompanyId`, `IX_Estimates_OpportunityId`,
`IX_Proposals_OpportunityId`, `IX_RateCardRates_LaborRoleId`). Isso importa mais agora do
que antes: com `Restrict`, todo `DELETE` no pai faz o SQL Server verificar a existência de
filho, e sem índice essa verificação seria um scan.

O inventário por tabela em [`schema-inventory.md`](schema-inventory.md) continua sendo a
lista completa de índices; ele é verificado contra o modelo real por `SchemaInventoryTests`.

---

## 5. O que esta Issue deliberadamente não faz

- **Não apaga dado nem reescreve linha.** `CRM038` é EXPAND puro: adiciona duas colunas
  geradas pelo banco e troca a ação de cinco FKs. Não há `UPDATE` de backfill porque não
  há valor a preencher — o SQL Server gera `rowversion` para toda linha existente.
- **Não muda a matriz de lifecycle.** Tornar uma FK `Restrict` não concede nem retira
  permissão de apagar; apenas impede que a permissão de apagar o pai vire, por acidente,
  permissão de apagar o filho.
- **Não obriga o cliente a enviar `rowVersion`.** Ver seção 3.
