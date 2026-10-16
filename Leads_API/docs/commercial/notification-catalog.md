# Catálogo de notificações internas

> Issue `Leads_API#49` · Epic `Leads_API#8` · Código: `NotificationCatalog.cs`

A base de notificações já existia — busca, `mark read`, deduplicação por `(usuário, tipo,
entidade)`. O que não existia era uma **política única** dizendo quais eventos merecem o
sino. Sem ela, cada serviço decidia por conta própria, e o caminho natural de um sino sem
política é virar um log de tudo: o ponto em que as pessoas param de olhar.

Este documento é o catálogo. O código o implementa; ele não é gerado a partir do código, e é
por isso que registra também **o que foi decidido não notificar**.

## O sino e a fila são coisas diferentes

| | Sino (notificações) | Fila de "Minha operação" (`#48`) |
| --- | --- | --- |
| Serve para | o que aconteceu **com** você | o que você **deveria fazer** |
| Interrompe | sim | não |
| Padrão | ligado para o que é dirigido a você | sempre visível |

É a linha que decide os padrões conservadores abaixo. Um negócio parado é trabalho a fazer, e
a fila já o mostra continuamente. Repetir a fila no sino treinaria o time a ignorar os dois.

## Eventos notificáveis

| Tipo | Categoria | Severidade | Janela de dedupe | Padrão | Retenção |
| --- | --- | --- | --- | :---: | --- |
| `LeadAssigned` | Assignment | Info | pontual | ligado | — |
| `OpportunityAssigned` | Assignment | Info | pontual | ligado | — |
| `ActivityDueToday` | Agenda | Info | 1 dia | ligado | 30 dias |
| `ActivityOverdue` | Agenda | Warning | 1 dia | ligado | 60 dias |
| `OpportunityStalled` | Pipeline | Warning | 7 dias | **desligado** | 90 dias |
| `OpportunityNoNextAction` | Pipeline | Info | 7 dias | **desligado** | 90 dias |
| `ProposalSent` | Commercial | Info | pontual | ligado | — |
| `ProposalExpiring` | Commercial | Warning | 1 dia | ligado | 30 dias |
| `ProposalExpired` | Commercial | Critical | 7 dias | ligado | 90 dias |
| `ProposalAccepted` | Commercial | Info | pontual | ligado | — |
| `ProposalRejected` | Commercial | Warning | pontual | ligado | — |
| `SecuritySessionsRevoked` | Security | Critical | pontual | **obrigatório** | — |

**"Pontual" significa janela zero: uma vez e nunca mais.** Atribuir um lead, o cliente
responder uma proposta — são fatos que não voltam a acontecer, e reavisar inventaria um
segundo fato. As janelas positivas são para condições contínuas, que continuam verdadeiras
enquanto ninguém age.

## O que deliberadamente **não** notifica

| Assunto | Por quê |
| --- | --- |
| Qualquer evento de timeline | A timeline é o histórico legível de um cliente, não uma fila de avisos. Notificar cada evento faria o sino repetir a tela inteira. |
| Qualquer registro de auditoria | `AuditLog` existe para compliance e investigação, com ator e antes/depois. Transformá-lo em notificação misturaria trilha técnica com interface comercial. |
| Criação e edição de empresa, contato e oportunidade | Quem fez, fez; quem não fez não precisa saber no mesmo segundo. Só a mudança de responsável interessa a alguém que não estava olhando. |
| Mudança de etapa do funil | É o trabalho acontecendo. Um aviso por movimentação transformaria um dia produtivo na maior enxurrada de notificações da semana. |
| Estimativa criada ou aprovada | Passo interno de preparo. O que o time acompanha é a proposta que sai dela. |
| Atividade concluída ou cancelada por você mesmo | Notificar alguém sobre a própria ação é o caso mais puro de ruído. |

A mesma lista vive em `NotificationCatalog.NotNotifiable`, com a razão escrita ao lado de
cada item — e há teste exigindo que a razão exista e seja substantiva. É o que impede o
catálogo de crescer por acúmulo: sem a razão escrita, a próxima pessoa adiciona o evento
porque "ninguém disse que não podia".

## Deduplicação

```
chave = tipo:entidade[:discriminante][:balde]
balde = ticks(momento) / ticks(janela)
```

- **Janela zero** produz chave sem balde. O fato é pontual e não deve voltar.
- **Janela positiva** produz chave com balde: a mesma causa colide dentro da janela e deixa
  de colidir na seguinte.
- O balde é divisão inteira, não data de calendário, para que a janela de sete dias não
  dependa de em que dia da semana o job rodou.
- O **discriminante** separa dois fatos sobre o mesmo registro — a mesma proposta gera
  "vencendo" e "vencida", e a mesma atribuição para pessoas diferentes gera avisos
  diferentes.

**A garantia é o índice único `UX_Notifications_User_DedupeKey`, não a consulta prévia.** Sob
dois jobs concorrentes, a consulta responde "não existe" para os dois.

### O defeito que isso corrige

O índice antigo era **único** em `(usuário, tipo, entidade)`, o que significava *"avise uma
vez e nunca mais"*. Uma atividade esquecida há um mês era avisada apenas no primeiro dia, e
o índice impedia qualquer novo aviso para sempre. A janela é a diferença entre **"não
repetir hoje"** e **"nunca mais avisar"**.

## Resolução

Um aviso não é apagado quando a causa acaba: ele é marcado com `ResolvedAt`.

`ResolvedAt` é distinto de `ReadAt` porque são fatos diferentes: **"eu vi" não é "já não
vale"**. Uma proposta respondida torna obsoleto o aviso de que ela estava vencendo, mesmo que
ninguém tenha aberto o sino. Apagar o registro para esconder isso destruiria o histórico de
que o aviso chegou a ser emitido — que é justamente o que se procura quando alguém pergunta
"por que ninguém viu isso?".

| Causa encerrada | Resolve |
| --- | --- |
| Atividade concluída ou cancelada | `ActivityOverdue`, `ActivityDueToday` |
| Proposta aceita ou recusada | `ProposalSent`, `ProposalExpiring`, `ProposalExpired` |

`GET /notifications` esconde os resolvidos por padrão; `?includeResolved=true` os traz.

## Preferências

A preferência é **por categoria**, não por tipo. Uma lista de doze interruptores não é
configuração, é um formulário que ninguém preenche. Categoria é a menor unidade sobre a qual
alguém consegue ter uma opinião: *"me avise quando me atribuírem algo"*, *"não me avise sobre
o funil"*.

**A ausência de linha significa "use o padrão do catálogo", nunca "desligado".** A diferença
importa: um padrão novo passa a valer para quem nunca opinou, e continua não valendo para
quem opinou. É por isso que `crm.NotificationPreferences` nasce vazia — semeá-la com o padrão
de hoje o congelaria para sempre.

### Segurança é obrigatória

`Security` não pode ser desligada. `PUT /notifications/preferences/Security` com
`isEnabled: false` responde `400`.

Quem consegue desligar o aviso de que a sessão dele foi derrubada por suspeita de roubo perde
justamente o alerta que existe para protegê-lo — e o atacante ganha silêncio de graça.

## Destino

Toda notificação acionável tem `ActionUrl`, montado em `NotificationTargets`:

| Entidade | Rota |
| --- | --- |
| `Activity` | `/app/activities/{id}` |
| `Lead` | `/app/leads/{id}` |
| `Opportunity` | `/app/opportunities/{id}` |
| `Proposal` | `/app/proposals/{id}` |
| `Auth` | `/app/profile` |

Centralizado porque a rota é parte do contrato com o Web: espalhar a montagem pelos serviços
garantiria que uma delas ficasse desatualizada na próxima mudança de rota. Há teste
exigindo que **todo** evento do catálogo tenha destino construível.

## Como adicionar um evento

1. Declare em `NotificationCatalog` — categoria, severidade, janela, padrão, retenção.
2. Garanta que `NotificationTargets` saiba montar a rota da entidade.
3. Despache por `INotificationDispatcher`. **Nunca** chame `Notification.Create` direto: o
   despachante é o único lugar onde catálogo, preferência, deduplicação e destino são
   aplicados, e o tipo fora do catálogo é recusado com erro declarado, não em silêncio.
4. Se o evento tiver uma causa que possa acabar, chame `ResolveAsync` no ponto em que ela
   acaba.

Antes de adicionar: releia a tabela do que **não** notifica. A pergunta certa não é "isso é
importante?" — quase tudo é. É *"a pessoa precisa ser interrompida por isso, ou basta que ela
encontre na fila quando for trabalhar?"*.

## Onde está o código

| Peça | Arquivo |
| --- | --- |
| Catálogo e lista do que não notifica | `src/BeTre.Leads.Application/Modules/Notifications/NotificationCatalog.cs` |
| Porta única de despacho | `.../Notifications/NotificationDispatcher.cs` |
| Rotas de destino | `.../Notifications/NotificationTargets.cs` |
| Job de condições contínuas | `.../Notifications/ActivityReminderService.cs` |
| Preferências e leitura | `.../Notifications/NotificationService.cs` |
| Testes de catálogo | `tests/BeTre.Leads.Tests/Notifications/NotificationCatalogTests.cs` |
| Testes de dedupe e preferência | `tests/BeTre.Leads.Tests/Notifications/NotificationDispatcherTests.cs` |
| Testes de ponta a ponta | `tests/BeTre.Leads.Tests/Notifications/NotificationPolicyApiTests.cs` |
| Testes de migration (SQL Server) | `tests/BeTre.Leads.Tests/Migrations/NotificationPolicyMigrationTests.cs` |
