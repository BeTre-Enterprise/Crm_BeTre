# Triagem de leads — lifecycle, prioridade e score

Documento normativo da Issue `Leads_API#33`. Três coisas que o CRM tratava como uma só:

| Pergunta | Responde | Quem decide |
| --- | --- | --- |
| Onde este lead está no fluxo? | `Status` | O sistema, seguindo a tabela de transições |
| O que eu atendo primeiro? | `Priority` | Uma pessoa |
| O que este lead promete? | `Score` | Uma regra determinística sobre os dados |

Misturar as três é o defeito clássico de fila de triagem: um status `Urgente` ao lado de
`Processado` obriga a escolher entre registrar o andamento e registrar a urgência, e o campo
passa a mentir sobre um dos dois.

---

## 1. Lifecycle

```
Created ──▶ Emailed ──▶ Processed  (terminal)
   │            │
   └────────────┴──────▶ Discarded (terminal)
```

`LeadLifecycle` é a tabela, em código. Ausência na tabela é transição proibida, e a recusa
**nomeia o que era possível** a partir do estado atual — "transição inválida" manda o usuário
adivinhar; dizer o que ele podia ter feito é a diferença entre um erro e uma instrução.

**Por que dois estados terminais.** `Processed` e `Discarded` são o que a triagem mede.
Desfazê-los pela tela apagaria a medida em vez de corrigi-la: um lead qualificado que
voltasse para `Created` deixaria a empresa convertida sem procedência, e um descarte desfeito
sumiria do relatório de qualidade da entrada. Correção de um caso legítimo é manutenção
assistida, não operação de tela.

Permanecer no mesmo estado também não é transição: "processar de novo" não é uma operação, e
aceitá-la esconderia um clique duplo em vez de recusá-lo.

`LeadLifecycleTests` verifica a tabela nos dois sentidos e prova que uma recusa **não deixa o
lead pela metade** — status, conversão e motivo continuam como estavam.

---

## 2. Prioridade

`Low` / `Normal` / `High` / `Urgent`, escolhida por uma pessoa, endereço próprio
(`PUT /api/v1/admin/leads/{id}/priority`).

- **Endereço próprio, e não campo do `PUT` de edição**, porque priorizar acontece na fila —
  sem abrir o cadastro — e porque assim a auditoria registra "mudou a prioridade" em vez de
  "editou o lead". A segunda resposta obriga quem investiga a comparar dois JSONs.
- **Nunca é alterada pelo cálculo de score.** Uma decisão que o sistema sobrescreve não é
  decisão; o time perderia justamente a capacidade de dizer "o sistema acha isto, eu acho
  aquilo".
- **Persistida como `int`**, e não como string igual ao `Status`, porque aqui a ordem é o
  ponto: uma coluna de texto ordenaria `'High' < 'Low' < 'Normal' < 'Urgent'` em ordem
  alfabética, exatamente ao contrário do que a tela promete. O risco do `int` é reordenar o
  enum e corromper o passado — `LeadScoringTests` fixa os valores para isso não passar em
  silêncio.

---

## 3. Score

Determinístico, de 0 a 100, sem aprendizado de máquina. Um modelo treinado precisaria de um
volume de conversão que o CRM ainda não tem, e entregaria um número que ninguém do time
comercial consegue contestar — o pior dos dois mundos: pouca precisão e nenhuma explicação.

| Componente | Teto | O que mede |
| --- | ---: | --- |
| `source` | 20 | Peso da origem comercial |
| `potential` | 20 | Empresa informada — o sinal de porte que o formulário coleta |
| `intent` | 25 | Telefone informado e quanto o lead escreveu |
| `fit` | 15 | Serviço e assunto informados |
| `recency` | 10 | Idade do lead |
| `interaction` | 10 | Movimento depois da entrada |
| **Total** | **100** | |

**Recência e interação são sinais separados** de propósito: um lead antigo com atividade
recente é o oposto de um lead antigo esquecido, e um componente só não distinguiria os dois.

**Spam alto zera a intenção.** Um formulário preenchido por robô tem telefone e texto longo
com folga; sem o corte em `SpamScore >= 0.7`, ele lideraria a fila justamente por ser
automatizado.

### Os pesos de origem

Ficam em código versionado (`LeadSourceWeights`), e não em coluna do catálogo, por governança:
o peso é uma regra do processo comercial, revisada em pull request, e não um atributo que
qualquer administrador muda no meio da tarde sem que ninguém saiba por que o ranking mudou.

Origem criada pela tela cai no peso padrão (`8`). Não é "origem ruim": o score ainda não sabe
classificá-la, e dizer isso com um peso neutro é mais honesto que empurrar o lead para o fim
da fila. Um teste garante paridade entre os pesos e o seed do catálogo.

### O score nunca aparece sozinho

`GET /api/v1/admin/leads/{id}/score` devolve o total **e os componentes**, cada um com pontos,
teto e a frase que explica o número. Número sem explicação é palpite com aparência de medida:
quem discorda não tem o que contestar, e quem concorda não sabe o que mudar.

O endpoint é leitura pura — não recalcula nem grava. Um `GET` que escreve é surpresa, e
surpresa em leitura só aparece quando alguém abre a tela duas vezes e vê números diferentes.

### Quando é recalculado

A cada escrita que muda a entrada: criação e edição do lead. Recalcular **não toca
`UpdatedAt`** — recalcular score é manutenção do sistema, não edição do registro, e contaminar
a data de alteração faria a base inteira parecer editada no dia em que as regras mudassem.

### Versão das regras

`ScoreVersion` acompanha cada score. Sem ela, um score calculado por uma regra antiga fica
indistinguível de um atual, e a fila mistura duas medidas diferentes sem avisar ninguém.

`ScoreVersion = 0` significa **nunca pontuado** — é o estado das linhas que já existiam quando
a `CRM039` rodou, porque as regras são C# e não têm como rodar dentro de uma migration.
`POST /api/v1/admin/leads/rescore?limit=N` repontua em lote e devolve quantos faltam.

Em lote e com teto porque a base tem dados reais: uma varredura sem limite tranca a tabela de
leads no meio do expediente.

---

## 4. A fila

`GET /api/v1/admin/leads` filtra por `status`, `priority`, `minScore`, `sourceId`, `ownerId`,
`service`, `company` e período, e ordena por `priority` ou `score`.

`sourceId` e `source` são filtros diferentes de propósito: o primeiro procura na classificação,
o segundo no texto bruto que a pessoa escreveu.

Ordenar por prioridade ou score sempre desempata por data de entrada. Quatro níveis e uma
escala de 0 a 100 empatam com frequência sobre a mesma fila; sem o desempate, a mesma página
recarregada mostra outra sequência.

O índice `IX_Leads_Priority_Score_CreatedAt` sustenta exatamente essa ordenação — sem ele,
montar uma página de vinte linhas obriga o SQL Server a ordenar a tabela inteira.

---

## 5. Conversão (Issue #35)

`POST /api/v1/admin/leads/{id}/convert` substitui semanticamente o `qualify`.

### Nem toda conversão tem negócio

`qualify` sempre criava oportunidade, porque nasceu como um comando só. Mas o contato que se
apresenta hoje e volta no ano que vem é uma conta legítima do CRM: forçar uma oportunidade
para registrá-lo enche o pipeline de linhas que nunca foram negócio, e o **forecast passa a
somar intenção**.

Com `createOpportunity: false` o lead fica igualmente convertido e rastreável — empresa,
contato, `QualifiedAt` e `QualifiedByUserId` gravados — e simplesmente não entra no funil.

`ConvertedOpportunityId` nulo significa "convertido sem oportunidade". Distinguir isso de
"criou e perdi o id" é o que permite reabrir o caso depois; por isso o campo é nulo de
propósito e `Guid.Empty` continua sendo recusado como id inválido.

### Contradição não passa em silêncio

Mandar termos de oportunidade com `createOpportunity: false` é recusado. Aceitar descartaria
dados que a pessoa digitou de propósito — e ela sairia da tela achando que salvou.

### Tudo em uma transação

Uma conversão pela metade deixaria uma empresa órfã e um lead que continua parecendo não
trabalhado — e a próxima pessoa criaria a empresa de novo. Empresa inexistente, contato de
outra empresa e etapa inativa recusam a operação inteira, sem rastro.

### Repetir devolve conflito

`409 lead_already_qualified`. Os ids já convertidos estão no próprio lead
(`convertedCompanyId`, `convertedContactId`, `convertedOpportunityId`), então quem recebeu o
conflito chega no que existe sem adivinhar — não é preciso devolvê-los no corpo do erro.

### O endpoint legado

`POST /{id}/qualify` continua existindo e **delega** para a conversão com
`createOpportunity: true`, que é exatamente o que ele sempre fez. Duas implementações do mesmo
fluxo divergiriam no primeiro ajuste, e o caminho legado é o que menos gente olha — seria o
primeiro a ficar para trás.

---

## 6. O que a conversão carrega adiante (Issue #36)

Converter um lead perdia o contexto que justificou o relacionamento.

### A origem viaja

`Opportunity` ganhou `SourceId`. Antes, o lead sabia que veio de uma indicação e o negócio
que nasceu dele não sabia — e *"quanto fechamos por origem"* só respondia pela metade do
funil, justamente a metade que ainda não virou receita.

A origem do lead é herdada, **salvo override explícito** em `opportunity.sourceId`. O override
existe para o caso legítimo em que o negócio nasce por um caminho diferente do que trouxe o
lead — o contato chegou pelo site e o negócio veio de uma indicação dele. Sem ele, a herança
seria uma regra que o usuário não consegue corrigir. A origem sobrescrita é validada como
qualquer outra: precisa existir e estar ativa.

`RegisterOrigin` só pode ser chamado uma vez. Origem que muda depois deixaria o relatório do
ano passado diferente do que ele era, e ninguém conseguiria explicar por quê.

### O caminho de volta

`Opportunity.ConvertedFromLeadId` guarda o lead que a originou — uma oportunidade nasce de no
máximo um lead, então a referência cabe nela sem mentir.

Para empresa e contato o caminho de volta é **consulta**, não coluna:
`GET /api/v1/admin/leads/converted-into?companyId=|contactId=|opportunityId=`. Uma empresa
recebe leads diferentes ao longo dos anos, e gravar "o lead de origem" nela escolheria um e
esconderia os outros. Por isso devolve lista, e por isso exige ao menos um alvo — sem filtro,
a consulta traria a base inteira como se todos tivessem virado o mesmo registro.

Sem FK de `Opportunities` para `Leads`: as tabelas vivem em schemas diferentes (`crm` e `dbo`),
e a procedência é um ponteiro de leitura — não pode impedir o soft delete de um lead nem
apagar a oportunidade que nasceu dele.

### Ownership

O responsável do lead é o padrão para empresa, contato e oportunidade, e a escolha explícita
no wizard vence. Nos dois casos o usuário é validado: dono inexistente ou inativo recusa a
conversão inteira.

### Contexto para o emissor

O resultado da conversão traz `convertedByUserId`, `ownerUserId`, `sourceId` e um bloco
`context` com o texto bruto da origem, serviço, assunto, mensagem, UTMs, página de captura,
score e prioridade.

Está ali para o emissor de `LeadConverted` (`Leads_API#81`) não precisar reconstruir nada com
uma segunda consulta — e a segunda consulta é **ambígua**: ela lê o lead depois da conversão,
quando ele já mudou de estado.

### O que o contexto não carrega

**IP e user-agent ficam de fora, de propósito.** São dados técnicos de captura: vivem atrás de
`leads.read-sensitive` no próprio lead e cada leitura deles é auditada. Repassá-los aqui os
colocaria em qualquer tela que mostre a conversão, inclusive na timeline comercial — que é
história para o time, não evidência forense. Um teste falha se eles aparecerem na resposta.
