# Busca global

`GET /api/v1/search?query=&limit=` e a caixa unica do topo do CRM: uma pergunta em texto livre,
resultados de varios tipos, ordenados juntos.

## Autorizacao vem antes da consulta

`search.read` e concedida a todos os papeis — ela decide se a caixa existe, nao o que ela
devolve. **Cada fonte tem a capability da tela correspondente, e a consulta so acontece se o
usuario a tiver.** A tabela por tipo esta em
[`security/permission-matrix.md`](security/permission-matrix.md#a-busca-global-filtra-por-fonte-nao-so-na-porta).

Antes disso, `search.read` era o unico portao: quem so podia ler o funil obtinha nome e e-mail
de todos os usuarios, o catalogo de servicos inteiro e a tabela de precos digitando duas letras.
As telas respeitavam as capabilities, e a caixa de busca era a porta dos fundos delas.

Os tipos negados voltam em `skippedForPermission`. Devolver silencio seria indistinguivel de
"nao existe nada com esse nome", e levaria a pessoa a concluir que o registro sumiu.

## Um teto por tipo, alem do total

Cada tipo devolve no maximo **5** resultados; o total respeita `limit` (1..30, padrao 15).

Com um unico `Take` global, uma empresa com trinta contatos "Silva" devolvia vinte contatos e
zero oportunidades — e o usuario concluia que a busca nao encontra oportunidades. O teto por
tipo existe para que o volume de um tipo nao seja lido como ausencia dos outros.

## O resultado se explica e sabe para onde ir

- `matches` diz **onde** o termo bateu (`{ field: "Contato", value: "Allan Jones" }`). Uma
  oportunidade chamada "Projeto BI" que aparece na busca por "silva" parece erro ate se saber
  que o nome do contato bateu.
- `actionUrl` diz **para onde ir**. A rota vem da API porque e ela que sabe o tipo; deixar cada
  tela montar o caminho faria todo consumidor repetir o mapa de rotas — e errar num deles.
  Rota inventada e pior do que resultado ausente: leva a 404 e parece registro apagado. Por
  isso `GlobalSearchServiceTests` prende as rotas dos tres tipos administrativos, que sao os
  que divergem do padrao `/app/<plural>/{id}`:

  | Tipo | Destino |
  | --- | --- |
  | `User` | `/app/users/{id}` |
  | `OpportunityStage` | `/app/opportunity-stages/{id}` |
  | `OpportunityCategory` | `/app/reference-catalogs/opportunity-categories` — nao ha tela de detalhe; o destino honesto e o catalogo onde ela e editada |
- `entityType` e um enum fechado, nao string livre: o Web desenha icone e rotulo por tipo, e um
  valor livre faria a tela ter um `default` silencioso no dia em que a API inventasse outro.

## Tipos com destino nao obvio

- `RateCard` e encontrada pelo nome do papel a que pertence — quem procura "Desenvolvedor" quer
  saber quanto custa a hora. O titulo carrega o valor (`Desenvolvedor — BRL 180,00/h`) porque,
  sem ele, o resultado era indistinguivel do proprio `LaborRole`: dois itens com o mesmo texto
  apontando para telas diferentes, e a pessoa escolhendo no escuro.
- `Estimate` e `Proposal` nao tem nome proprio; o titulo e a versao (`Proposta v3`) e o subtitulo
  e o negocio, que e como as pessoas se referem a elas.

## Ranking

`Rank` e deterministico de proposito — exato (300) > prefixo (220) > contido (140) > match
indireto (90) — somado a um peso fixo por tipo. Determinismo importa mais do que sofisticacao:
a mesma busca precisa devolver a mesma ordem, senao o resultado "pula" entre duas digitadas e a
pessoa perde de vista o item que ja tinha visto.

## Termo e normalizacao

- Menos de **2** caracteres nao consulta nada (e `skippedForPermission` volta vazio: nada foi
  negado, nada foi perguntado).
- A partir de 4 digitos, o termo tambem e comparado apenas pelos digitos contra telefone,
  WhatsApp e CNPJ. Quem atende uma ligacao digita o numero como aparece no celular, nao como foi
  salvo; sem isso a busca por telefone so funcionava para quem lembrasse a mascara do cadastro.

## Custo

Todas as consultas sao `AsNoTracking` e **projetam** antes de materializar — nenhuma entidade e
carregada. A busca dispara a cada tecla digitada, e trazer agregados inteiros ai custaria caro.

As colunas de nome, e-mail, telefone e CNPJ tem indice (ver
[`data/schema-inventory.md`](data/schema-inventory.md)). Vale registrar o limite honesto: um
`Contains` vira `LIKE '%termo%'`, que nao faz *seek* nesses indices — o que segura o custo e o
teto por tipo aplicado dentro de cada consulta, nao o indice. Substituir isso por full-text
search e uma decisao com custo operacional proprio, e nao pertence a esta Issue.

`GlobalSearchServiceTests` prende os dois lados: o teto por tipo com 400 registros de cada tipo
batendo o mesmo termo, e o `ChangeTracker` vazio depois da busca como prova de que a consulta
projetou.
