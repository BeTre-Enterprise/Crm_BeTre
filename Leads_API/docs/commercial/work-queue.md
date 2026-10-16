# Fila de trabalho — "Minha operação"

> Endpoint: `GET /api/v1/crm/work-queue` · Issue `Leads_API#48` · Epic `Leads_API#8`

Este documento existe porque a Issue pede uma ordem **explicável**. Uma fila cuja ordem
ninguém consegue justificar vira discussão semanal — "por que isso está em primeiro?" — e o
código deixa de ser resposta aceitável quando a pergunta vem de quem vende.

## O que a fila é, e o que ela não é

| | `GET /crm/my-work` | `GET /crm/work-queue` |
| --- | --- | --- |
| Responde | "quantos" | "quais, e por quê" |
| Retorna | contadores agregados | registros nomeados |
| Serve para | saber o tamanho do dia | decidir o próximo clique |

As duas convivem de propósito. O contador diz "6 atividades abertas, 1 atrasada"; a fila diz
*qual* está atrasada, *há quantos dias*, *de qual cliente* e *para onde ir*. Um vendedor não
trabalha um contador.

## Não existe dispensar item

Não há endpoint de dismiss, e a ausência é o requisito — não uma etapa que ficou para depois.

Um item sai da fila quando o trabalho é feito:

| Item | Sai quando |
| --- | --- |
| `OverdueActivity`, `ActivityDueToday` | a atividade é concluída ou cancelada |
| `UntriagedLead` | o lead é processado, descartado ou qualificado |
| `StalledOpportunity` | o negócio muda de etapa |
| `OpportunityWithoutNextStep` | alguém agenda a próxima conversa |
| `OpportunityCloseDateOverdue` | a data prevista é atualizada, ou o negócio fecha |
| `ExpiringProposal`, `ExpiredProposal` | a proposta é aceita, recusada ou devolvida a rascunho |

Um item que se pode esconder vira um aviso que se aprende a fechar sem ler. Se algum dia a
fila mostrar ruído, o conserto é a regra que o produz — não um botão de silenciar.

## A ordem

```
rank = severidade × 1000 + clamp(urgênciaEmDias, 0, 999)
```

Duas partes, nesta ordem de importância:

1. **A severidade decide o bloco.** `Critical` (3) > `High` (2) > `Medium` (1) > `Low` (0).
   Nada de urgência média passa na frente de algo crítico, por mais antigo que seja. O peso
   de mil é maior que qualquer urgência possível, e o `clamp` garante que continue sendo:
   sem ele, um negócio parado há 1.200 dias apareceria acima de uma proposta vencida.
2. **A urgência em dias desempata dentro do bloco.** Entre duas ligações atrasadas, a de
   doze dias vem antes da de dois.

Empate de pontuação é resolvido por **prazo crescente** (sem prazo por último) e depois por
**identidade**. Não é preciosismo: sem o terceiro critério, dois itens de mesma pontuação
trocariam de lugar entre um F5 e o outro, e a fila perderia a única coisa que a torna
confiável.

## Severidade por tipo

| Tipo | Severidade | Urgência (dias) | Regra |
| --- | --- | --- | --- |
| `OverdueActivity` | `Critical` se atraso ≥ 7 dias **ou** prioridade `Urgent`; senão `High` | dias de atraso | O atraso é o próprio custo |
| `ActivityDueToday` | `High` se prioridade `High`/`Urgent`; senão `Medium` | 0 | Ainda não falhou; o horário do prazo desempata |
| `UntriagedLead` | `High` se idade ≥ 3 dias; senão `Medium` | dias desde a atribuição | A chance de resposta cai a cada dia de silêncio |
| `StalledOpportunity` | `Critical` se dias na etapa > 2× o prazo da etapa; senão `High` | dias na etapa − prazo da etapa | O limite vem da etapa, não de um número fixo |
| `OpportunityCloseDateOverdue` | `High` | dias desde a data prevista | O forecast já está errado |
| `OpportunityWithoutNextStep` | `Medium` | dias na etapa | Depende de alguém lembrar dele |
| `ExpiredProposal` | `Critical` | dias desde o vencimento | O cliente já pode ter desistido |
| `ExpiringProposal` | `High` | janela (3) − dias restantes | Ainda dá para renovar ou cobrar |

O prazo de `StalledOpportunity` sai de `OpportunityStages.AttentionDays`: "parado" em
qualificação e "parado" em negociação são coisas diferentes, e quem configurou o funil já
disse quanto tempo cada etapa aguenta. Etapa sem prazo definido nunca produz item — sem um
número acordado, "parado" viraria opinião do código.

## Um negócio, um item

Uma oportunidade pode estar parada, sem próximo passo e com o fechamento vencido ao mesmo
tempo. Ela produz **um** item, com o sinal mais grave decidindo o tipo e os demais escritos
no motivo. Três linhas para o mesmo trabalho fariam o vendedor resolver uma e continuar
vendo duas — que é exatamente como uma fila perde credibilidade.

## Visibilidade

Os papéis de quem pergunta decidem **quais fontes são consultadas**, não o que é escondido
depois: a fonte negada pela matriz de permissões não é lida.

| Fonte | Capability exigida |
| --- | --- |
| Atividades | `activities.read` |
| Leads | `leads.read` |
| Oportunidades | `opportunities.read` |
| Propostas | `proposals.read` |

Papel desconhecido recebe fila vazia — negar por omissão, nunca permitir por omissão.

`?ownerId=` é limitado a `Admin` e `GestorComercial`. Sem essa guarda, o parâmetro viraria
uma janela para a agenda de qualquer colega.

## Teto por fonte

Cada fonte contribui no máximo **200 itens** (`WorkQueueRanking.MaxItemsPerSource`). O
ranking é global, então todos os candidatos precisam ser materializados antes de ordenar, e
o teto é o que impede uma carteira abandonada por seis meses de virar uma consulta de dez
mil linhas.

Quando o teto é atingido, a resposta traz `isTruncated: true`. Os totais em `countsByType`
continuam vindo do banco, independentes do teto: "a fila mostra 200" e "existem 200" não
podem ser confundidos, porque a segunda frase convence o vendedor de que ele está em dia.

## Custo de consulta

Uma consulta por fonte, nunca uma por item. Cada projeção resolve os nomes de contexto
(empresa, contato, negócio) por `join` e os derivados — como "existe próxima atividade?" —
por subconsulta correlacionada, tudo no mesmo SQL. Buscar o nome da empresa depois, item a
item, transformaria uma fila de cinquenta linhas em cinquenta e uma viagens ao banco.

Contagem de dias e classificação de severidade acontecem **depois** de materializar, sobre a
página já limitada: fazê-las em SQL exigiria `DATEDIFF`, que não tem tradução no provider
InMemory dos testes de integração — e a consulta cairia para avaliação no cliente sem avisar,
varrendo a tabela inteira.

## Fuso

"Hoje" é resolvido no fuso de quem pergunta (`?timeZone=`, IANA; padrão
`America/Sao_Paulo`). Sem isso, a fila de quem trabalha às 22h em São Paulo já mostraria as
atividades de amanhã como sendo de hoje.

## Onde está o código

| Peça | Arquivo |
| --- | --- |
| Regra de ordenação (pura) | `src/BeTre.Leads.Application/Modules/WorkQueue/WorkQueueRanking.cs` |
| Orquestração e visibilidade | `src/BeTre.Leads.Application/Modules/WorkQueue/WorkQueueService.cs` |
| Consultas por fonte | `src/BeTre.Leads.Infrastructure/Modules/WorkQueue/Repositories/WorkQueueRepository.cs` |
| Testes de ranking | `tests/BeTre.Leads.Tests/WorkQueue/WorkQueueRankingTests.cs` |
| Testes de visibilidade | `tests/BeTre.Leads.Tests/WorkQueue/WorkQueueVisibilityTests.cs` |
| Testes de ponta a ponta | `tests/BeTre.Leads.Tests/WorkQueue/WorkQueueApiTests.cs` |
