# Versionamento de proposta

> Como uma negociação se registra (Leads_API#60). Implementação em
> `Domain/Proposals/Proposal.cs`; invariantes em
> `tests/BeTre.Leads.Tests/Proposals/ProposalVersionDomainTests.cs`.

## O documento que saiu da empresa não volta

Até a Issue #60 existia `ReturnToDraft`: uma proposta **enviada**, recusada ou expirada podia
voltar para rascunho e ter o conteúdo substituído. Depois disso o documento que o cliente
tinha na mão e o registro que ficou no banco eram coisas diferentes, e a diferença era
invisível — não havia como responder *"o que estava na proposta que ele recusou"*.

A operação foi removida. Negociar cria uma **versão nova**:

```
POST /api/v1/proposals/{id}/revisions   { "reason": "Cliente pediu escopo menor" }
→ 201 com a versão nova, em rascunho
```

A anterior fica intacta, com o status que alcançou. É isso que torna a v1 imutável de fato, e
não pela disciplina de quem opera.

| Estado da versão | O que aceita |
| --- | --- |
| `Draft` | Editar, enviar, remover. |
| `Sent` (dentro da validade) | Aceitar, recusar, **originar versão nova**. |
| `Sent` (validade vencida) | **Originar versão nova.** Aceitar e recusar são recusados. |
| `Rejected` | **Originar versão nova.** |
| `Accepted` | Nada. Negócio fechado não se renegocia por cima; o caminho é outro negócio. |

As duas linhas de `Sent` são o mesmo registro: o vencimento é **derivado**, e a seção
[O ciclo de vida](#o-ciclo-de-vida-issue-63) explica por quê.

## A linhagem

`DerivedFromProposalId` e `RevisionReason` ficam na versão **nova**. Carimbar a antiga seria
alterar o documento que já saiu da empresa — e o motivo pertence a quem abriu a rodada nova,
não a quem recebeu a anterior.

Sem a linhagem, três versões do mesmo negócio são três propostas soltas numeradas em
sequência, e não a história de uma negociação.

O clone copia o conteúdo, e não a referência: itens e seções nascem com ids próprios. Editar a
v2 não pode alcançar o que o cliente já tem na mão.

## A linha do tempo

```
GET /api/v1/opportunities/{opportunityId}/proposals/versions
```

Número, situação, valor e as datas de cada passo — o que a linha do tempo precisa para ser
desenhada, da mais antiga para a mais nova. Itens, seções e textos ficam de fora: buscar o
documento inteiro de cada versão para desenhar uma linha do tempo faria a tela baixar tudo
várias vezes. Quem quer o documento abre a versão.

## A estrutura versionada (Issue #61)

`crm.ProposalVersions` existe e é preenchida. Ela é a estrutura que separa **identidade
comercial** de **conteúdo versionado**, e durante o rollout ninguém lê dela para operar: a
aplicação continua sobre `crm.Proposals`, e a remoção da estrutura antiga é etapa **Contract**
posterior, depois da validação.

### A chave é o id da proposta de origem

Anexos, PDFs arquivados, eventos de timeline e registros de auditoria apontam para o id da
proposta. Gerar ids novos para as versões desligaria cada PDF já emitido do documento que ele
representa. A versão nasce com o **mesmo id** — e por isso nenhum anexo precisou ser reescrito,
e nenhum ficou órfão.

Pelo mesmo motivo, itens e seções não foram duplicados: eles referenciam `ProposalId`, que
continua resolvendo. Copiá-los criaria duas cópias do mesmo dado e duas verdades sobre qual é
a boa.

### A regra de agrupamento

Todas as linhas da mesma oportunidade pertencem à mesma proposta, e a identidade é a **versão
de menor número**.

Isso não é suposição. `GetNextVersionAsync` numerava versões por oportunidade com um único
sequencial, e `UX_Proposals_OpportunityId_Version` impedia repetição: não existia como criar
duas propostas comercialmente distintas no mesmo negócio. A regra lê a decisão que já estava
tomada, em vez de inventar uma.

### Escrita dupla durante o rollout

`LeadsDbContext.SaveChangesAsync` projeta a versão sempre que uma proposta é criada ou
alterada. Sem isso a estrutura nova ficaria congelada no instante em que a migração rodou, e a
conferência que precede o Contract compararia a origem com uma foto vencida.

A projeção vive no contexto, e não no serviço, porque o serviço tem oito caminhos que gravam
proposta — criar, atualizar, enviar, aceitar, recusar, revisar, arquivar, remover — e lembrar
de projetar em cada um é o tipo de disciplina que falha na nona vez.

### O relatório de exceção

Na conferência pós-upgrade, comparar contagem, conteúdo campo a campo, soma de valores por
oportunidade e anexos. Os casos de exceção a listar (não "corrigir") são: numeração com
buraco, identidade sem v1, e as propostas que passaram pelo antigo "voltar para rascunho".

Essa última merece nome: para elas, **o conteúdo apresentado ao cliente não está no banco** —
ele foi sobrescrito quando a operação existia. O que sobrou como evidência são o PDF
arquivado, a timeline e o audit. Essas linhas migram como estão e ficam listadas, porque
inventar o conteúdo perdido seria pior do que declarar a perda.

## As naturezas do item (Issue #62)

O item só sabia ser quantidade × preço. Uma mensalidade, uma taxa de setup e um piloto sem
cobrança viravam a mesma coisa no documento, e a contrapartida não financeira exigia inventar
um valor — normalmente zero, que **o cliente lê como "de graça", o comercial lê como "não
cobrado desta vez" e o relatório soma como uma venda de R$ 0,00**. Três leituras do mesmo
número.

| Natureza | O que exige | O que entra no total |
| --- | --- | --- |
| `OneTime` | quantidade e preço | o valor cheio |
| `Recurring` | quantidade, preço, frequência e intervalo | **um ciclo** |
| `NonFinancial` | descrição e contrapartida | nada |

`nature` ausente significa `OneTime` — é o que todo item era antes, e é o que o cliente que
ainda não conhece o campo continua mandando.

### O recorrente contribui com um ciclo

Somar doze meses no mesmo número que uma taxa única faria o total da proposta significar duas
coisas ao mesmo tempo: quem lesse "R$ 60.000" não saberia se é o que se paga agora ou o que se
paga no ano. O documento mostra o valor do ciclo e a frequência ao lado; multiplicar é decisão
de quem lê, com a informação à vista.

### O fim se declara de uma forma só

Data **ou** número de ciclos, nunca os dois: o documento ficaria com duas respostas para "até
quando", e a que vale seria a que o leitor olhasse primeiro. Nenhum dos dois é prazo
indeterminado, que é um caso real e não a ausência de informação — `isIndefinite` diz isso
explicitamente.

### Sem cobrança não é cobrança de zero

O item `NonFinancial` não tem quantidade nem preço, e **não entra nos totais**. Zero seria um
preço; a ausência é a verdade. A contrapartida é obrigatória — `Case`, `Testimonial`,
`Referral`, `Partnership`, `MarketAccess`, `Validation` ou `Other` — porque "sem cobrança" não
pode significar "sem contrapartida": o documento diria o que a empresa entrega e não diria o
que ela recebe.

Nada disso gera fatura: o CRM não cobra, e a natureza existe para o documento dizer a verdade,
não para virar billing.

### O snapshot do catálogo

`ServiceCatalogCode` e `ServiceCatalogName` ficam no item, pelo mesmo motivo do snapshot da
linha de estimativa (#57): renomear o cadastro não pode reescrever um documento que o cliente
já recebeu. O id continua sendo a rastreabilidade; o que ele deixa de ser é a fonte do
conteúdo.

A versão nova preserva a natureza de cada item. Recriar tudo como cobrança única transformaria
uma mensalidade em taxa e um piloto em venda de R$ 0,00 — silenciosamente, e justo quando a
negociação continua.

## O ciclo de vida (Issue #63)

A tabela acima diz o que cada estado aceita. Esta seção diz **quem garante** — porque até a
Issue #63 três dessas regras eram descrições, e não código.

### Vencer não é um comando

`ProposalStatus.Expired` existia no enum, o PDF sabia escrever "Expirada" e havia um tipo de
notificação `ProposalExpired`. Nada no sistema **atribuía** esse status. Uma proposta com
validade em março continuava `Sent` no banco em setembro, e podia ser aceita — registrando
que o cliente concordou com termos que tinham deixado de valer meio ano antes, e levando esse
preço para o valor do negócio ganho.

A correção não foi criar um job que carimba `Expired`. Vencer acontece **sozinho**, no
instante em que a data passa, e um job roda depois: entre o vencimento real e a passagem do
job, o banco e o calendário discordariam, e a tela mostraria "aguardando resposta" sobre um
documento que já não vale. A fila de trabalho já derivava do mesmo jeito (`validUntil <
hoje`); gravar o status criaria um **segundo mecanismo para o mesmo fato**, com duas respostas
possíveis para "está vencida?".

Então o vencimento continua derivado, em um lugar só — `Domain/Proposals/ProposalExpiry.cs` —
e passou a ter dois efeitos que antes não tinha:

- **A API recusa** aceitar ou recusar uma proposta vencida, com a data do vencimento na
  mensagem e o caminho à vista: abrir a versão seguinte, com validade nova.
- **As respostas trazem `effectiveStatus`** ao lado de `status`. `status` é o que está
  gravado; `effectiveStatus` é o que o leitor deve acreditar. Quem consome a API não precisa
  reimplementar a conta — e as três telas que fariam isso não podem divergir entre si.

### O aceite encerra a negociação

Duas versões enviadas do mesmo negócio podiam ser aceitas em sequência. A oportunidade era
marcada como ganha duas vezes, com dois valores diferentes, e qual deles aparecia no relatório
dependia de quem clicou por último.

Aceitar uma versão fecha o negócio: depois disso nenhuma outra versão da mesma oportunidade
aceita, recusa ou origina versão nova (`409 proposal_negotiation_closed`). Para vender de
novo, o caminho é outra oportunidade — que é o que uma segunda venda é.

### Um rascunho aberto por vez

Abrir revisão sobre revisão criava duas versões editáveis do mesmo negócio ao mesmo tempo. As
duas se pareciam com "a próxima", ninguém sabia qual seria enviada, e a que não fosse ficava
no histórico como uma versão que existiu sem nunca ter existido para o cliente.

`409 proposal_draft_already_open` enquanto houver rascunho aberto no negócio, dizendo qual é.
Enviar ou remover o rascunho libera.

A regra vale nos **três** caminhos que criam rascunho — à mão, a partir da estimativa e por
revisão. Guardar apenas a revisão deixaria a regra de pé com uma porta aberta ao lado:
`POST /opportunities/{id}/proposals` criaria o segundo rascunho sem passar por ela.

### Repetir a chamada não repete o efeito

Duplo clique, retry de rede e reprocessamento de fila são o caminho normal, não a exceção. Os
três comandos de decisão respondem a isso da mesma forma: a segunda chamada é **recusada**, e
não silenciosamente reaplicada.

- Aceitar duas vezes: a segunda cai em "só proposta enviada aceita" — e `acceptedAt` continua
  sendo o instante da primeira, não o da última tentativa.
- Enviar duas vezes: a segunda cai em "só rascunho se envia".
- O marco na timeline não duplica, porque `SourceEventId` é a chave do fato e não da chamada.

Não há `rowVersion` em aceitar e recusar, e é deliberado: o conteúdo de uma proposta enviada já
é imutável, então não existe a edição concorrente contra a qual o carimbo protegeria. A corrida
que sobra — duas pessoas decidindo ao mesmo tempo — é resolvida pelo próprio estado, que só
aceita a transição uma vez.

### O que a proposta conta na timeline

`TimelineEventTypes.ProposalCreated`, `ProposalSent`, `ProposalAccepted` e `ProposalRejected`
já existiam, e a CRM041 os usou uma vez para reconstruir o histórico a partir do AuditLog — mas
o fluxo nunca passou a emitir nenhum. A timeline de proposta parou no dia do backfill.

Agora criar, enviar, revisar, aceitar e recusar escrevem o marco. `SourceEventId` carrega tipo
e id, então reenviar ou reprocessar o mesmo fato não cria uma segunda linha na história do
cliente.

**Vencimento não entra.** Um estado derivado não tem momento de ocorrência: escrever o evento
na primeira leitura poria na história um horário que depende de quem olhou primeiro. Quem
precisa agir sobre proposta vencida encontra na fila de trabalho, que deriva do mesmo jeito.

E o marco não substitui o AuditLog: ele continua guardando antes/depois, ator e metadados para
investigação. São duas perguntas — "o que aconteceu com este cliente" e "quem mexeu nisto" — e
por isso dois destinos.

## O ciclo administrativo (Issue #64)

A tarefa original pedia *"excluir proposta em qualquer fase, somente Admin, com auditoria"*, e
o domínio tinha `IsDeleted` **sem nenhuma porta que o acionasse**: o estado existia, a operação
não. Atender ao pé da letra faria uma proposta real desaparecer do histórico comercial, e o PDF
que o cliente recebeu passaria a apontar para nada.

O que existe agora são três operações com semânticas diferentes, e a diferença é o ponto:

| Operação | O que faz | Quem | Onde vale |
| --- | --- | --- | --- |
| **Cancelar** | A empresa retirou a proposta. Status gravado, com motivo e instante. | `proposals.decide` | `Draft` e `Sent` |
| **Remover** | Sai das listas do dia. Nada sai da tabela. | `proposals.delete` | qualquer estado |
| **Apagar** | Sai da tabela. | `proposals.delete` | só o rascunho órfão |

### Cancelar não é recusar

Desistir de uma proposta enviada só tinha dois caminhos, e os dois mentiam: registrar como
**recusada** — que põe no relatório de perdas uma decisão que o cliente não tomou — ou deixar
**em aberto para sempre**, esperando uma resposta que ninguém espera.

`Cancelled` também é o oposto de `Expired`, e é por isso que os dois não se confundem: cancelar
é um comando, com ator, motivo e instante, e por isso **gravado**; vencer é o calendário
andando, e por isso **derivado**. A mesma proposta não pode estar nos dois estados, e a ordem
importa: cancelada permanece cancelada mesmo depois de a validade passar.

Uma proposta já **decidida** não se cancela. Aceita ou recusada, a resposta do cliente já
existe, e sobrescrevê-la com a nossa desistência apagaria o único registro do que ele
respondeu — o `400` diz isso. E se **outra versão** do negócio foi aceita, o `409` da #63 vale
aqui também: o aceite encerrou a negociação.

Cancelar encerra aquela versão, não a negociação: a rodada seguinte continua sendo o caminho
normal, e `Cancelled` origina versão nova como `Sent`, `Rejected` e vencida.

### Remover é arrumação, e tem volta

Vale em qualquer estado, porque arrumar lista não é decisão comercial: uma v1 substituída por
três versões seguintes polui a tela do mesmo jeito, tenha ela sido recusada, cancelada ou
apenas esquecida.

O motivo é obrigatório e fica **na linha**, não só no audit: quem abrir a lista completa daqui
a um ano precisa ler por que aquilo saiu de circulação sem cruzar com outra tabela. O que sai
volta por `restore`, e o motivo sai junto na volta — ele descrevia uma saída que deixou de
valer.

A lista completa é **pedida, nunca herdada**: `includeRemoved=true` exige `proposals.delete`, e
`proposals.read` continua vendo só a operação do dia. A lista do dia a dia não pode virar o
arquivo morto por acidente.

### Apagar da tabela só o que nunca participou de nada

Um rascunho nunca enviado, sem documento arquivado e sem versão posterior nascida dele é uma
linha que não explica nada a ninguém — apagá-la não perde história porque não há história. Tudo
o mais é documento que já existiu para alguém além de quem o escreveu, e apagar a linha não
apaga o fato: apaga a possibilidade de explicá-lo.

`ProposalHardDeletePolicy` responde com a **lista de motivos**, e não com um booleano. "Não
pode" sem "por quê" faz quem opera tentar de novo pela lateral — mudar o status na mão, apagar o
anexo antes, pedir um `DELETE` ao administrador. O impedimento explicado é o que evita a
tentativa seguinte, e a resposta ainda diz qual é a alternativa.

Timeline e AuditLog **sobrevivem** à remoção, de propósito: é deles que se reconstitui que
houve um rascunho e que alguém o removeu. Contá-los como impedimento tornaria a regra
inalcançável — todo rascunho tem pelo menos o marco de criação desde a #63, e nenhuma proposta
jamais sairia.

A projeção em `crm.ProposalVersions` sai junto, e a remoção mora em `ProposalRepository.Remove`
e não no `SaveChangesAsync` como a escrita dupla. A assimetria é deliberada: a **atualização**
precisa ser automática porque o serviço grava proposta por oito caminhos e lembrar de projetar
em cada um falha na nona vez; a **remoção** tem um chamador só, para sempre.

### Uma porta, com a variante destrutiva explícita

```
DELETE /api/v1/proposals/{id}?reason=...                  → 200, fora das listas
DELETE /api/v1/proposals/{id}?reason=...&permanent=true   → 204 se órfão, 409 com os motivos
```

Duas rotas de exclusão fariam a mais perigosa parecer só mais uma; o parâmetro obriga a
escrever a palavra.

## O documento (Issue #65)

O desenho do PDF morava dentro do `ProposalService`: cerca de mil linhas de HTML no meio das
regras de envio, aceite e recusa. As duas coisas mudam por motivos diferentes — lifecycle muda
quando a regra comercial muda, layout muda quando o BrandBook muda — e, juntas, o HTML ficava
no caminho de quem procurava a regra, e o serviço tinha de ser aberto para trocar uma cor.

`ProposalDocumentRenderer` recebe um **`ProposalDocumentSnapshot`** e mais nada: sem
repositório, sem catálogo, sem relógio. A mesma entrada desenha o mesmo documento, hoje e daqui
a um ano — era isso que faltava para o PDF arquivado poder ser conferido contra a versão que o
originou. Até o instante de emissão entra como dado, porque é o único valor que muda entre duas
gerações.

### O que o documento não dizia

| Faltava | O que acontecia |
| --- | --- |
| **Para quem** | A capa dizia só "PROPOSTA COMERCIAL". Duas rodadas do mesmo negócio, impressas, eram indistinguíveis. |
| **Qual versão** | Idem — e "qual delas o cliente aprovou" não tinha resposta no papel. |
| **Recorrência** | Uma mensalidade saía pelo valor de **um ciclo**, sem dizer que era mensal: lida como preço total. |
| **Sem cobrança** | Saía como quantidade `0` e `R$ 0,00` — que o cliente lê como "de graça". A contrapartida da #62 não chegava ao papel. |

A natureza que a #62 modelou no domínio agora chega ao documento: uma coluna **Cobrança** diz
"Única", "Mensal, por prazo indeterminado" ou "Sem cobrança", os itens sem cobrança imprimem
`—` no lugar de valores, e a contrapartida acordada aparece ao lado da descrição. Duas notas de
rodapé explicam o que o cliente precisa saber para ler o total: recorrente entra por um ciclo,
sem cobrança não entra.

### O documento não é uma tela

Duas frases foram removidas porque afirmavam o contrário:

- *"premissas comerciais vigentes no CRM no momento da geração"* — o PDF arquivado passa a ser
  falso no instante seguinte à emissão se ele promete refletir o estado atual.
- **"Status atual da proposta"** na tabela financeira: dois PDFs da mesma versão, gerados em
  dias diferentes, diziam coisas diferentes. O status vive no CRM; o documento carrega a
  identidade da versão e a validade.

### Um defeito que só aparecia no caso vazio

O `colspan` da linha "nenhum item" estava dentro de uma string crua **sem `$`**: a expressão ia
para o atributo literalmente, e o HTML saía quebrado exatamente na proposta sem itens. Corrigido
e travado por teste.

### A ordem é a que veio

O renderizador não reordena nada: a sequência dos itens é a da consulta (`SortOrder`), montada
por alguém na tela da estimativa (#58). O PDF é o mesmo documento, e reordenar aqui faria o
papel discordar da tela.

## O aceite congela o acordo (Issue #66)

Aceitar uma versão passou a criar `CommercialAgreement`, dentro da mesma transação: a condição
fechada vira registro próprio, imutável, que não depende de a proposta continuar nas listas nem
de o catálogo continuar igual. Documentado em [`commercial-agreement.md`](commercial-agreement.md).

## O cliente decide pelo link (Issue #67)

Uma versão enviada pode ganhar um link público, pelo qual o cliente lê o documento e responde sem
entrar no CRM. O link aponta para **uma versão**, o token não é guardado (só o hash), toda recusa
devolve a mesma resposta, e a decisão passa pelas mesmas regras de domínio da porta interna.
Documentado em [`public-proposal-link.md`](public-proposal-link.md).

## O que ainda não foi feito

A **leitura** ainda é a antiga: `ProposalService` e `ProposalRepository` continuam operando
sobre `crm.Proposals`. É o que a #61 chama de compatibilidade de leitura durante o rollout, e
é deliberado — trocar a fonte no mesmo passo em que ela é preenchida tiraria a possibilidade
de conferir se o preenchimento está certo antes de depender dele.

A etapa **Contract** — apontar a aplicação para `crm.ProposalVersions` e remover as colunas de
conteúdo de `crm.Proposals` — só acontece depois de a reconciliação passar limpa, e é Issue
posterior.
