# Preferências de comunicação

O que cada contato aceita receber, **por canal e por finalidade** — e o único lugar que decide
se uma mensagem pode sair.

## `can-send` é o único portão

`GET /api/v1/contacts/{id}/communication-preferences/can-send?channel=&purpose=`

Qualquer automação futura passa por aqui. Uma segunda regra escrita dentro de um serviço de
envio discordaria desta no primeiro caso de borda — e o caso de borda é alguém recebendo
mensagem depois de ter pedido para parar.

A decisão é uma função pura do domínio (`CommunicationGate`), sem estado e sem I/O, com tabela
verdade em teste.

## A hierarquia das negativas

Nesta ordem, e não em outra: inverter qualquer par produz ou spam, ou um cliente que não recebe
a proposta que pediu.

| # | Condição | Efeito |
| --- | --- | --- |
| 1 | Canal `Blocked` | nada sai, **nem transacional** |
| 2 | Finalidade `Blocked` | nada sai naquela finalidade |
| 3 | Canal ou finalidade `OptOut` | comercial não sai |
| 4 | Finalidade `OptOut` | transacional também não sai |
| 5 | Transacional, sem opt-out | **sai** — a base legal é a execução do que foi combinado |
| 6 | Comercial, com `OptIn` | sai |
| 7 | Comercial, `Unknown` | **não sai** |

### Ausência não é consentimento

`Unknown` recusa a comunicação comercial. Converter ausência em permissão é o erro que
transforma uma base de contatos em lista de disparo, e é o único que ninguém percebe do lado de
dentro.

### Comercial e transacional são finalidades separadas

Porque a **base legal é diferente**. Uma proposta que a pessoa pediu chega pela execução do que
foi combinado; uma novidade comercial precisa de consentimento.

Sem a distinção só haveria dois caminhos ruins: exigir opt-in para mandar a proposta que o
cliente está esperando, ou usar a necessidade da proposta como desculpa para mandar qualquer
coisa. O opt-out comercial **não** impede a proposta — mas um opt-out explícito na finalidade
transacional, sim.

### `Blocked` não é `OptOut`

`Blocked` é para quando continuar escrevendo seria problema — pedido formal, denúncia, endereço
que rejeita em definitivo. Só ele recusa também o transacional.

## Canais são independentes

Quem aceitou receber e-mail **não** aceitou receber WhatsApp. Uma linha por contato, canal e
finalidade; tratar os canais como um só transformaria um consentimento em dois.

`purpose` nulo é **o canal inteiro** — é ali que mora o bloqueio geral. "Não me mande mais
e-mail" não é sobre um assunto, e sim sobre o canal.

## Idempotência

`PUT` com o mesmo estado devolve `200` e não escreve nada. Um pedido de opt-out chega duas vezes
com facilidade: o cliente clicou duas vezes, o cliente de e-mail pré-carregou o link, a
integração repetiu o webhook. Nenhum desses casos pode virar erro na cara de quem pediu para
sair — nem duplicar evidência.

## Estado e evidência são coisas diferentes

| | Onde | Sobrescrito? |
| --- | --- | --- |
| **Estado efetivo** | `CommunicationPreferences` | sim, a cada mudança |
| **Evidência histórica** | `CommunicationPreferenceChanges` | **nunca** |

O histórico não tem um só método de escrita depois do construtor, e é por isso que serve como
prova: um histórico que pode ser corrigido não prova nada. Sem ele, um opt-out seguido de
opt-in não deixaria vestígio — e a pergunta que aparece depois é exatamente *"quando ela pediu
para sair, e o que aconteceu entre uma coisa e outra"*.

A FK do histórico é `Restrict`: apagar o contato não pode apagar a prova de que ele pediu para
parar de receber.

## Opt-in exige base legal

Uma permissão que ninguém sabe de onde veio é a primeira coisa que alguém pede quando a
permissão é questionada. O domínio recusa `OptIn` sem `legalBasis`.

A evidência é **curta de propósito** (500 caracteres). Guardar o texto inteiro do e-mail em que
alguém pediu para sair seria manter mais dado pessoal do que a evidência exige — e evidência é
o único motivo de guardar qualquer coisa ali.

## LGPD

| Ação | O que acontece |
| --- | --- |
| **Export** | as preferências do titular entram, com estado e evidência |
| **Anonimização** | a **evidência** é apagada; o **estado permanece** |

Apagar o opt-out devolveria a pessoa para a lista de disparo no dia seguinte, o que é o oposto
do pedido dela. A anonimização existe para atender o pedido, não para desfazê-lo — e um teste
verifica que o portão continua recusando o envio depois dela.

A política de retenção declara `CommunicationPreference / ConsentEvidence` com ação
`EvidenceAnonymizedWithContactStatePreserved` e prazo `0`: a preferência **não expira**. Um
prazo de retenção sobre um "não me mande" seria um prazo para voltar a mandar.

## Duas trilhas, dois leitores

- O **histórico** é a evidência perante o titular: o que ele disse, quando, e de onde veio.
- A **auditoria** (`CommunicationPreferenceChanged`) é o registro técnico de quem operou.

A evidência não vai para a auditoria: ela contém texto do titular, e a trilha técnica não
precisa dele para cumprir o seu papel.

## Fora de escopo

CMP corporativo, workflow jurídico e o envio em si. Este módulo responde *"pode?"*; quem envia
é outra Issue, e ela é obrigada a perguntar aqui.
