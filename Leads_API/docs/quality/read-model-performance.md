# Performance dos read models

## Como isto é medido, e por que não com cronômetro

Cada read model é executado **duas vezes** contra SQL Server de verdade: com uma linha em
cada coleção e com quarenta. Se o número de consultas mudar entre as duas execuções, há N+1 —
e a diferença diz quantas consultas a mais por linha.

A alternativa seria cronometrar. **Cronômetro em CI mede a máquina, não a consulta**: a mesma
tela passa numa execução e falha na seguinte porque outro job pegou a CPU, e o time aprende a
re-rodar o pipeline até passar. Contagem de comando é determinística e responde exatamente a
pergunta que interessa: *o custo cresce com o volume?*

`ReadModelQueryBudgetTests` faz isso. `QueryCounter` é um `DbCommandInterceptor` que conta os
comandos enviados.

## Baseline e resultado

| Read model | Antes | Depois | O que mudou |
| --- | ---: | ---: | --- |
| Empresa 360 | 21 | **15** | cinco contagens de oportunidade e três de atividade viraram duas consultas com agregação condicional |
| Contato 360 | 15 | **11** | a mesma agregação, do mesmo jeito |
| Oportunidade 360 | 20 | **18** | as três da agenda viraram uma |
| Busca global | *não executava* | **13** | ver abaixo |

**Nenhum dos quatro cresce com o volume.** Com uma linha ou com quarenta, o número é o mesmo.

### A agregação condicional

Cinco números da mesma tabela custavam cinco idas ao banco:

```csharp
OpenOpportunityCount:  await opportunities.CountAsync(x => x.Status == Open, ct),
OpenOpportunityValue:  await opportunities.Where(...).SumAsync(...),
WonOpportunityCount:   await opportunities.CountAsync(x => x.Status == Won, ct),
...
```

Um `SUM(CASE WHEN ...)` responde os cinco de uma vez. A latência de uma tela é dominada por
ida e volta quando cada consulta é barata, e a Empresa 360 é a tela mais aberta do CRM.

`GroupBy(_ => 1)` não devolve linha quando a conta não tem negócio nenhum — daí o resultado
ser opcional, e os `?? 0`.

### A busca global não executava

Ela não estava lenta: ela **não rodava** contra SQL Server. Duas construções não são
traduzíveis, e o provider InMemory dos testes de integração avaliava as duas no cliente.
Corrigido em `Leads_API#161`, e o achado veio de montar estes testes — que são os primeiros a
exercitar esses read models contra um banco relacional de verdade.

É a lição que vale registrar: **teste de integração sobre InMemory não prova que a consulta
existe**.

## O que já estava certo

- **Projeções explícitas.** Nenhum dos read models carrega entidade para mapear em memória;
  todos projetam para o DTO na própria consulta.
- **Sem tracking.** `AsNoTracking()` em toda leitura.
- **Sem N+1.** Nenhuma coleção é percorrida com consulta dentro do laço — foi por isso que a
  parte "não cresce com o volume" passou de primeira em todos os quatro.
- **Limites.** `ApiStandardsTests` já verifica que toda listagem paginada recusa `pageSize`
  acima do máximo e cai para o padrão. Os 360 recebem `listSize` e usam `Take`.

## O que deliberadamente não foi feito

**Nenhum cache.** Nem in-process, nem Redis. Nenhuma medição aqui mostrou uma consulta cara o
suficiente para justificar o custo — e cache num read model autorizado é um caminho conhecido
para servir a alguém o que outra pessoa podia ver.

**Nenhum índice novo.** Os filtros e ordenações destes quatro read models já batem em índices
existentes. Índice que não tem consulta para justificar é escrita mais lenta em troca de nada.

**Nenhuma otimização das contagens que atravessam tabelas diferentes.** `NoteCount`,
`AttachmentCount`, `EstimateCount` e `ProposalCount` continuam uma consulta cada: juntá-las
exigiria `UNION` sobre tabelas sem relação, e a legibilidade que se perde não paga a ida ao
banco que se ganha.

## Mexer no orçamento

Os orçamentos têm folga de propósito. Eles existem para pegar alguém acrescentando cinco
consultas de uma vez, não para congelar o número atual — um teste que quebra a cada mudança
legítima é um teste que alguém vai desligar.

Se a mudança se justifica, mova o orçamento **no mesmo PR** e diga por quê. A mensagem de
falha pede isso.

O que **não** tem folga é a comparação entre um e quarenta: essa é exata, e uma diferença ali
é sempre N+1.
