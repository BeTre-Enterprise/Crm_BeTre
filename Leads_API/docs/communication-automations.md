# Automações de relacionamento

Regras determinísticas que mandam felicitação de aniversário e mensagens de relacionamento
sem que ninguém precise lembrar. O que este documento explica é onde estão as travas, porque
a diferença entre uma automação útil e um incidente é inteiramente onde estão as travas.

## O job vem desligado

`COMMUNICATION_AUTOMATION_ENABLED` tem valor padrão **falso**.

Diferente do lembrete de atividade, que só grava notificação interna, este job manda e-mail
para cliente. Um job desses que ligasse sozinho no primeiro deploy mandaria mensagem antes de
alguém conferir template, regra ou preferência — e não há como desfazer.

Ligar é uma decisão de operação, tomada num momento em que alguém está olhando.

| Variável | Padrão | Para quê |
| --- | --- | --- |
| `COMMUNICATION_AUTOMATION_ENABLED` | `false` | liga o job |
| `COMMUNICATION_AUTOMATION_INTERVAL_MINUTES` | `60` | de quanto em quanto se pergunta "tem alguém para cumprimentar hoje" |
| `COMMUNICATION_AUTOMATION_TIMEZONE` | `America/Sao_Paulo` | que dia é hoje para quem recebe |

O fuso importa: um aniversário é uma data no calendário de quem recebe, não em UTC. Rodando em
UTC, quem faz aniversário dia 1º seria cumprimentado no dia 31 do mês anterior durante as três
primeiras horas do dia brasileiro. Fuso desconhecido **não** cai para UTC em silêncio — o
sistema registra o erro.

## A regra não é um fluxo

Uma regra tem tipo, template e hora. Ela **não** tem condição, ramificação, ordem de passos nem
público configurável.

Cada um desses campos seria o começo de um construtor de fluxo, que está explicitamente fora de
escopo. O público sai do próprio tipo: aniversário da pessoa alcança quem tem essa data
cadastrada, e mais ninguém.

| Tipo | De onde vem o alvo | Quem recebe |
| --- | --- | --- |
| `PersonBirthday` | data `PersonBirthday` de um contato | o próprio contato |
| `CompanyAnniversary` | data `CompanyAnniversary` de uma empresa | o contato principal da conta |
| `RelationshipAnniversary` | data `RelationshipStart` de contato ou empresa | o contato, ou o principal da conta |

A regra **nasce desligada**, e ligar exige duas coisas: template ativo, e template que só use
variáveis que a automação sabe preencher. Sem essas checagens, a regra rodaria todo dia,
pularia tudo e não avisaria ninguém — o pior dos dois mundos, porque parece que está
funcionando.

Uma regra de relacionamento também recusa template **transacional**. Com ele, a automação
passaria por cima do opt-out: o portão libera transacional para quem nunca respondeu, e é
exatamente quem uma felicitação não deveria alcançar.

## A idempotência é uma restrição de banco

A chave é `regra + contato + ano + canal`, e `UX_CommunicationDeliveries_IdempotencyKey` é
única.

A linha nasce **antes** da tentativa de entrega, e é essa ordem que faz o índice valer como
trava: duas execuções simultâneas tentam inserir a mesma chave, uma perde, e a que perdeu
descobre isso sem ter mandado nada. Sem lock distribuído, sem fila, sem "verifica se já existe"
que duas execuções passariam por cima entre a verificação e a escrita.

Consequências diretas:

- rodar o job duas vezes no mesmo dia manda uma mensagem;
- reiniciar o processo no meio de uma execução não duplica nada;
- o aniversário de 2027 é uma ocorrência nova, e não uma repetição da de 2026.

## As verificações, na ordem em que acontecem

Cada uma pode recusar o envio, e a ordem é da mais barata para a mais cara.

1. **Já tratamos esta ocorrência?** A chave de idempotência. É a recusa mais comum e a mais
   barata de descobrir.
2. **O template está ativo?** Ele pode ter saído de circulação entre ligar a regra e rodar o
   job. → `TemplateInactive`
3. **Pode enviar?** `CommunicationGate`, o mesmo portão de
   [`communication-preferences.md`](communication-preferences.md). → `NotAllowed`
4. **Tem endereço?** → `NoAddress`
5. **O texto renderiza?** Variável sem valor bloqueia. → `RenderFailed`

A preferência vem **antes** do endereço de propósito. Quem pediu para sair e depois teve o
e-mail apagado do cadastro deve aparecer como "não autorizado", e não como "sem endereço" — a
segunda leitura convidaria alguém a preencher o campo e mandar assim mesmo.

## `Skipped` não é falha

Pular é a decisão correta registrada. Um opt-out respeitado não é um problema a investigar, e
misturá-lo com falha faria o painel gritar todo dia sem nada errado acontecendo — até ninguém
mais olhar.

Por isso o resumo da execução separa `sent`, `skipped`, `failed`, `alreadyHandled` e
`withoutRecipient`. Este último conta as datas de empresa sem contato principal: não geram
linha, porque não há a quem associá-la, mas entram na contagem — uma conta que nunca é
cumprimentada por falta de contato principal é um problema de cadastro, e some se ninguém
contar.

O motivo do `Skipped` é **classificado**, e não texto livre: "opt-out", "Opt Out" e "cliente
pediu para sair" seriam três respostas para a mesma coisa, e nenhuma chegaria a um relatório.
Nenhum dos valores carrega PII.

## Retry: só quando é seguro

Três condições, todas necessárias:

- a falha é **transitória** — repetir um endereço inexistente devolve o mesmo erro para sempre;
- ainda há tentativa dentro do limite de **3** — sem limite, um provedor fora do ar vira um
  laço;
- o envio **não** foi entregue — o custo de um retry indevido é a segunda mensagem idêntica na
  caixa do cliente.

A classificação é feita no momento do erro e fica gravada. Um retry que decidisse relendo a
mensagem de erro reprocessaria um endereço inexistente para sempre.

O registro publica `canRetry`, e a interface usa esse campo em vez de decidir por conta
própria: um botão de retry que aparece quando o servidor recusaria é um botão que mente.

**A preferência é conferida de novo no retry.** Entre a falha e a nova tentativa a pessoa pode
ter pedido para sair, e a mensagem que estava esperando não pode sair depois disso.

## O histórico não guarda o que já existe

`CommunicationDeliveries` **não** tem corpo nem endereço.

O corpo está na revisão do template, que é imutável e vem referenciada por número — é por isso
que a imutabilidade de [`communication-templates.md`](communication-templates.md) importa aqui.
O endereço está no contato. Copiar os dois para o histórico criaria uma segunda base de dado
pessoal, com retenção própria e sem finalidade que a justifique.

O log da execução segue a mesma regra: contagens e a data, sem nome de ninguém. Quem investiga
um envio específico vai ao histórico, que é autorizado.

## As variáveis que a automação preenche

| Variável | Valor |
| --- | --- |
| `contato.nome` | nome completo |
| `contato.primeiroNome` | primeiro nome, para o texto não soar como carta de cobrança |
| `empresa.nome` | nome da conta |

Lista curta de propósito. Cada variável nova é um dado pessoal a mais atravessando o caminho de
envio, e a pergunta antes de acrescentar uma é sempre "qual mensagem precisa disso".

Um template pode declarar o que quiser; se declarar algo fora desta lista, **ligar a regra é
recusado**. Descobrir isso na ativação é melhor do que descobrir todo dia como `RenderFailed`.

## O que aparece na timeline comercial

Entrega e falha definitiva viram fato na timeline do contato. Falha transitória e `Skipped`
não — a primeira se resolve na próxima tentativa, e o segundo é decisão técnica correta que na
história comercial viraria uma linha por aniversário dizendo que nada aconteceu.

Os dois eventos compartilham o `SourceEventId` derivado do id do envio, então a falha
definitiva de uma tentativa e a entrega do retry não viram dois eventos.

O evento carrega canal, finalidade, template, revisão, status e o `deliveryId` — nenhum trecho
da mensagem. Detalhes em [`timeline/event-catalog.md`](timeline/event-catalog.md).

## Quem pode o quê

| Capability | Admin | Gestor | Comercial | Leitura |
| --- | :---: | :---: | :---: | :---: |
| `communication-automations.read` | sim | sim | sim | sim |
| `communication-automations.write` | sim | sim | — | — |

Ligar uma regra é a ação com maior alcance do módulo: a partir dali o sistema manda mensagem em
nome da empresa sem ninguém apertar nada. Quem ligou e quando fica em `AuditLog`.

## WhatsApp, quando chegar

O canal já existe no vocabulário — `CommunicationChannel.WhatsApp`, preferência própria,
chave de idempotência que inclui o canal — e nada dele está implementado. Quando existir,
entra como adapter de entrega (ver [ADR-0007](architecture/adr-0007-providers-externos.md)),
não como módulo de negócio novo.

O ponto que importa aqui: consentimento é **por canal**. `OptIn` no e-mail não vale para
WhatsApp, e isso não é uma regra a escrever depois — está implementada e testada.

## Fora de escopo

Fila distribuída, construtor visual de fluxo, campanhas massivas e IA. Nada aqui decide
conteúdo ou destinatário por inferência — o sistema lê datas cadastradas, pergunta ao portão se
pode enviar, e entrega.
