# Métricas comerciais

O backend é a fonte única. O Web lê e desenha; ele não recalcula nada — duas contas para o
mesmo número divergem no primeiro caso de borda, e a divergência só aparece na reunião de
fechamento, quando ninguém mais sabe qual das duas estava certa.

As fórmulas vivem no domínio, sem estado e sem I/O:

- `Domain/Analytics/CommercialMetrics.cs` — taxas, ciclo, tempo por etapa, ticket, tendência;
- `Domain/Opportunities/Terms/OpportunityCommercialMetrics.cs` — MRR, ARR, TCV e ponderado.

Ambas com teste de tabela (`CommercialMetricsTests`).

## A regra que atravessa todas

**Ausência de dado não vira zero.** Zero é uma afirmação — "perdemos tudo", "fecha no mesmo
dia", "não vale nada" — e nenhuma delas é verdade quando o que houve foi ausência de casos.
Toda taxa sem denominador é nula; todo tempo sem amostra é nulo; um TCV sem prazo definido
permanece indeterminado.

Por isso toda taxa devolve `{ value, numerator, denominator }`: "38%" não diz se são 3 de 8 ou
380 de 1000, e as duas leituras sustentam decisões diferentes.

## Período, fuso e registros fora de escopo

| Regra | Como |
| --- | --- |
| Período | `from`/`to`, ambos opcionais. Sem período, tudo entra. Período invertido é recusado com `400` — um vazio se lê como "não vendemos nada". |
| Fuso | `timeZoneId`, padrão `America/Sao_Paulo`, ecoado na resposta. "Este mês" é fronteira de calendário: um negócio ganho às 22h de 31/01 em São Paulo pertence a janeiro, e o mesmo instante em UTC já é fevereiro. |
| Fuso desconhecido | cai no padrão, não recusa a leitura — trocaria um relatório deslocado por nenhum relatório. |
| Removidos | `IsDeleted` fica fora de toda contagem. Um negócio apagado não "foi perdido". |
| Filtros | `ownerId`, `sourceId`, `categoryId` entram **antes** da agregação. Filtrar depois daria a taxa de um responsável dividida pelo total da equipe. |

## As métricas

### Pipeline (`GET /api/v1/analytics/pipeline`)

| Métrica | Numerador / conteúdo | Denominador / escopo | Sem dado |
| --- | --- | --- | --- |
| `openCount`, `openValue` | negócios com status `Open` | todos os abertos no recorte | `0` — aqui zero é a verdade: não há negócio aberto |
| `weightedPipeline` | Σ (melhor valor × probabilidade) | só negócios abertos **com** probabilidade | **nulo** se nenhum tem probabilidade — assumir 100% apresentaria o bruto com outro nome |
| `averageTicket` | Σ valor dos ganhos no período | quantidade de ganhos **com valor informado** | **nulo**; ganho sem valor sai dos dois lados, senão um cadastro incompleto derruba a média |
| `mrr` | Σ termos recorrentes normalizados por mês | negócios abertos | `0` |
| `arr` | `mrr × 12` | — | `0` |
| `tcv` | Σ (única + recorrente × ciclos) | negócios abertos **com prazo determinado** | **nulo** quando todo o funil é indeterminado |
| `tcvIndeterminateCount` | quantos ficaram fora do TCV | — | `0` |
| `stages[].advanceRate` | saídas da etapa no período | entradas na etapa no período | **nulo** sem entradas |
| `stages[].timeInStage` | dias entre entrar e sair | passagens **concluídas** | tudo nulo, `sampleSize: 0` |

### Conversão (`GET /api/v1/analytics/conversion`)

| Métrica | Numerador | Denominador | Sem dado |
| --- | --- | --- | --- |
| `winRate` | negócios ganhos no período | negócios **fechados** no período | nulo |
| `lossRate` | negócios perdidos no período | os mesmos fechados | nulo |
| `leadConversion` | leads criados no período que viraram oportunidade | leads **criados** no período | nulo |
| `salesCycle` | dias entre criação e fechamento | só os **ganhos** | tudo nulo |
| `stalledCount` | abertos sem atividade futura marcada | — | `0` |
| `proposalsPending` | enviadas, dentro da validade | — | `0` |
| `proposalsExpired` | enviadas, validade vencida, sem decisão | — | `0` |

## Decisões que valem registro

**O pipeline ponderado usa o melhor valor disponível de cada negócio.** TCV quando os termos o
determinam; valor esperado quando não. Não é a mesma base para todas as linhas, e isso é
deliberado: o valor esperado é o campo que a pessoa preenche como "quanto vale este negócio", e
os termos são o detalhamento dele. Exigir termos completos deixaria de fora a maior parte do
funil no começo da vida do CRM — um número menor, e não mais correto.

**O denominador da taxa de ganho são os fechados, não os existentes.** Contar o funil inteiro
faria a taxa cair sempre que a equipe prospecta bem — o oposto do que o indicador deveria
dizer.

**O ciclo de venda conta só os ganhos.** Um negócio perdido em uma semana encurtaria o ciclo
sem ninguém ter vendido mais rápido.

**A mediana acompanha a média.** Um negócio parado dois anos antes de fechar desloca a média de
toda a equipe, e "nosso ciclo é de 210 dias" não descreve negócio nenhum. A distância entre as
duas é o próprio aviso de que há caudas; `sampleSize` diz se a conta se sustenta.

**O tempo por etapa vem do histórico, não do estado atual.** O estado atual sabe apenas há
quanto tempo o negócio está onde está; as etapas por onde ele passou — as que interessam —
ficariam invisíveis. A primeira passagem usa a data de criação como marco: o histórico registra
movimentos, e o negócio nasce já dentro de uma etapa, então sem esse marco a etapa por onde
todos passam seria a que menos apareceria.

**Passagem em curso não entra.** Contá-la como concluída faria a média mudar de valor a cada
abertura do painel, sem nada ter acontecido.

**"Parado" é ausência de próximo passo, não idade.** Um negócio de seis meses com reunião
marcada para amanhã não está parado; um de três dias sem ninguém responsável por nada está.

**Tendência é nula sem base.** De zero para qualquer coisa a variação percentual é infinita:
"+∞%" e "+100%" são os dois jeitos errados de escrever "começou agora", e a tela precisa poder
dizer isso com palavras.

## Custo

Duas leituras separadas, e não um endpoint que devolve tudo: o painel pede as duas de uma vez,
mas um relatório de conversão não precisa carregar o funil inteiro, e uma resposta monolítica
cobraria sempre o custo maior.

As consultas projetam antes de materializar, e os termos dos negócios abertos vêm em **uma**
consulta agrupada em memória — uma por negócio seria uma consulta por linha do funil.
`CommercialAnalyticsApiTests.Volume_representativo_nao_multiplica_consultas_por_negocio` prende
isso com 60 negócios e 20 passagens de etapa.

## As consultas traduzem para SQL

O provedor InMemory dos testes avalia no cliente tudo o que não sabe traduzir. Uma consulta com
um método próprio dentro do `Where` de um `IQueryable` passa em todo teste que use InMemory e
falha na primeira chamada contra SQL Server — com `InvalidOperationException`, ou seja, a tela
de indicadores fora do ar sem que nenhum teste tenha reclamado.

Aconteceu aqui: `window.Contains(x.WonAt)` dentro de uma consulta. As datas passam a entrar
como comparações diretas, e `Window.Contains` é explicitamente só para coleção já
materializada.

`CommercialAnalyticsSqlTests` roda as duas leituras contra SQL Server de verdade, com e sem
cada filtro — cada combinação produz uma consulta diferente, e basta uma não traduzir para a
tela cair. Verificado que o teste **falha** quando o `Contains` volta.

Pelo mesmo motivo, o recorte por opportunity usa `join` com a consulta filtrada, e não
`Contains` de uma lista de ids: a lista viraria uma cláusula `IN` com milhares de parâmetros —
o jeito de a consulta parar de funcionar exatamente quando o funil cresce.

## Fora de escopo

BI financeiro, receita recebida, contas a receber e data warehouse. Estas métricas descrevem o
funil comercial, não o caixa.
