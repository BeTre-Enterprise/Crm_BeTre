# Modelo de preço comercial

> Fonte de verdade de custo → preço para **Estimativa** e **Proposta** (Leads_API#56).
> A implementação está em `Domain/Pricing/PricingCalculator.cs`, e a tabela de casos que a
> verifica em `tests/BeTre.Leads.Tests/Pricing/PricingCalculatorTableTests.cs`.

## A cadeia

```
TotalCost   = Σ linhas (horas × valor/hora do momento da composição)
GrossPrice  = TotalCost × (1 + MarkupPercent / 100)
FinalPrice  = GrossPrice − DiscountAmount + AdjustmentAmount
```

| Campo | O que é | Regra |
| --- | --- | --- |
| `TotalHours` | Soma das horas das linhas. | Arredondado em 2 casas. |
| `TotalCost` | Soma dos totais das linhas. É **custo**, não preço. | Arredondado em 2 casas, e igual à soma das linhas gravadas. |
| `MarkupPercent` | Margem em **pontos percentuais**: `20` são vinte por cento. | `0` a `1000`. |
| `GrossPrice` | Custo com markup, antes de negociação. | Derivado. |
| `DiscountAmount` | Abatimento em dinheiro. | `0` ≤ desconto ≤ `GrossPrice`. |
| `AdjustmentAmount` | Correção final em dinheiro; aceita sinal negativo. | Livre, desde que `FinalPrice` ≥ 0. |
| `FinalPrice` | O que o cliente paga. | Derivado. É o número que fecha o documento. |
| `TotalPrice` | O nome de `FinalPrice` no contrato da API. | Escrito do mesmo cálculo; ver abaixo. |

Todos os valores são calculados **no servidor**. O cliente manda horas, markup, desconto e
ajuste, e recebe de volta números que ele não calculou — inclusive porque o valor/hora de
cada linha não vem do cliente, e sim da tabela de preços vigente.

## `MarkupPercent` é percentual, não fração

Até a Issue #56 o campo se chamava percentual e guardava fração: `0.2` significava 20%, e o
limite `10` significava 1000%. Quem digitasse `20` querendo vinte por cento era recusado com
"MarkupPercent invalido", sem explicação de qual era a unidade esperada.

O único lugar do sistema que sabia a verdade era o PDF que ia para o cliente, e ele sabia
porque multiplicava por 100 na hora de imprimir — a fórmula certa escondida na borda, longe
de onde o valor era validado.

A migration `CRM052` converteu os valores gravados em `Estimates`, `Proposals` e
`PricingTemplates`. **Os totais não foram recalculados**: `0.2` fração e `20` por cento
produzem exatamente o mesmo `GrossPrice`, então a conversão preserva o significado de cada
linha — e recalcular reescreveria o preço de documentos aprovados, que é justamente o que
não pode mudar por alteração externa.

## Arredondamento

Dinheiro tem duas casas, e o arredondamento acontece **em cada degrau**, não só no fim.
`MidpointRounding.AwayFromZero`: meio centavo sobe.

Antes da #56 o total da estimativa somava `LineTotal` não arredondado enquanto a coluna
`decimal(18,2)` arredondava calada na gravação. O documento mostrava linhas que não davam o
total por alguns centavos, e não havia como dizer qual dos dois números estava certo.

## `TotalPrice` e `FinalPrice`

São o mesmo valor. `TotalPrice` é anterior à cadeia de markup/desconto/ajuste, de quando
preço e custo eram a mesma coisa; `FinalPrice` nasceu com a cadeia. As duas colunas são
escritas no mesmo lugar, a partir do mesmo cálculo, e não podem divergir — a consulta 6 do
script de reconciliação existe para provar que nada entrou por um caminho fora do domínio.

Aposentar a coluna é passo **Contract**, ainda não executado: o cliente Web e o fluxo de
proposta leem `totalPrice`, e removê-la agora quebraria os dois sem necessidade.

## O que a linha guarda (Issue #57)

| Campo da linha | Papel |
| --- | --- |
| `LaborRoleId` | **Rastreabilidade**: de onde a linha veio. |
| `LaborRoleName`, `LaborRoleLevel` | **Conteúdo**: o que estava escrito no orçamento. |
| `HourlyRateSnapshot` | O preço aplicado, congelado no momento da composição. |
| `Description` | O texto que o vendedor escreveu para a linha. |

O nome do papel era resolvido por `join` no momento da leitura. Renomear um cadastro — de
"Dev Pleno" para "Engenheiro de Software II" — reescrevia retroativamente toda estimativa
antiga: um documento aprovado há um ano passava a exibir um cargo que só existe hoje, e
ninguém conseguia relacionar o que o cliente recebeu com o que o sistema mostra.

O id de origem continua na linha. O que ele deixou de ser é a **fonte do conteúdo**:
reconstituir o passado não pode depender de um cadastro que o presente tem o direito de
alterar.

- **Clonar herda o snapshot**, e não reconsulta o cadastro: o clone é uma variação da mesma
  composição, e reconsultar faria a cópia divergir do original no dia seguinte a um
  "renomear".
- **Recompor um rascunho atualiza o snapshot.** Congelar vale para o que foi composto, não
  para o que está sendo composto agora — o nome que entra é o de hoje, como o preço.
- **A proposta gerada da estimativa usa o snapshot como título** quando a linha não tem
  descrição. Antes ia "Linha da estimativa" impresso no documento que o cliente recebe.
- Linhas anteriores ao backfill da CRM054 podem ter snapshot nulo; a leitura cai no cadastro
  atual nesse caso, que é o comportamento antigo e a única coisa que há para mostrar. A coluna
  segue anulável de propósito: um Contract que a exigisse transformaria uma linha órfã em
  falha de upgrade, sem ganho.

A estimativa **não** tem vínculo com o catálogo de serviços — esse vínculo existe no item de
proposta (`ProposalItem.ServiceCatalogItemId`). Criar um na linha de estimativa seria inventar
uma relação que o produto não tem.

## A ordem da composição (Issue #58)

A ordem era a do `Id`, que é um GUID. Na prática não havia ordem: a sequência que o vendedor
montou se perdia no primeiro reload, e a proposta saía com os itens embaralhados — inclusive
no PDF que vai para o cliente. Um orçamento tem ordem porque a leitura tem ordem: descoberta
antes de entrega, o item caro explicado antes do acessório.

`EstimateLine.SortOrder` e `ProposalItem.SortOrder` guardam a posição, e todas as leituras
ordenam por ela (`SortOrder`, depois `Id` como desempate).

- **Quem numera é o agregado**, não o cliente. Ele manda a sequência; a estimativa atribui
  0..n-1. Aceitar o número pronto deixaria a composição com buracos e empates conforme cada
  tela decidisse contar.
- **`PUT /api/v1/estimates/{id}/lines/order`** é operação própria. Reordenar não altera preço,
  horas nem descrição, e passar pela edição completa faria um arrastar-e-soltar reenviar — e
  recalcular — tudo o que ele não mexe.
- **`lineIds` é a sequência completa.** Um subconjunto deixaria as linhas ausentes na posição
  antiga e criaria empate; um id de outra estimativa moveria a linha de outra pessoa.
- **`rowVersion` é obrigatório aqui**, diferente do `approve`: a ordem é justamente o tipo de
  mudança que a próxima gravação apaga sem deixar rastro, e duas pessoas arrastando linhas ao
  mesmo tempo perderiam o trabalho da primeira em silêncio.
- **Rascunho apenas.** A ordem faz parte do documento que o cliente recebeu.
- **Clone e proposta herdam a sequência.** A proposta gerada da estimativa é a mesma leitura;
  reordenar sozinha faria o documento contar outra história.
- Reorder fica no AuditLog e **não** na Timeline: mudar a ordem de leitura de um rascunho não
  é um fato comercial.

O backfill da CRM056 numera as composições existentes por `ROW_NUMBER() OVER (ORDER BY Id)`.
Não é uma ordem boa, e é de propósito: é exatamente a que a API já devolvia e que está nos
PDFs já emitidos. Trocá-la reordenaria documentos que o cliente já recebeu. A ordem melhora a
partir da primeira vez que alguém reordenar; o passado fica como estava.

## Ciclo de vida da estimativa

| Estado | O que aceita |
| --- | --- |
| `Draft` | Editar, aprovar, clonar, remover (soft delete). |
| `Approved` | Apenas clonar. |

- **Rascunho é precificado no momento da composição.** Editar um rascunho parado há meses usa
  a tabela de hoje, não a do dia em que ele nasceu — senão o vendedor manda a proposta sem
  saber que o custo mudou no meio do caminho.
- **Aprovar congela.** A partir daí a estimativa explica o preço de uma proposta que saiu da
  empresa; nem as linhas nem os totais mudam de novo.
- **Aprovada não é removível.** Sumir com ela deixa a proposta citando um número sem origem.
  O caminho é clonar e montar a versão nova.
- `rowVersion` é conferido no `PUT` e, quando enviado, também no `approve`. Aprovar é decidir
  olhando números: um rascunho editado depois que a tela carregou congelaria um valor que
  quem aprovou nunca viu. Exigir o campo no `approve` é passo Contract, pendente de o cliente
  Web passar a enviá-lo.

## Versão de estimativa não é versão de proposta

`Estimate.Version` é sequencial **por oportunidade** e serve para distinguir composições
alternativas do mesmo negócio ("v1 com equipe reduzida, v2 completa"). Clonar cria a próxima
versão em rascunho, copiando linhas e premissas com os valores/hora congelados da origem.

`ProposalVersion` é outra coisa: o documento que o cliente recebeu, e cada reenvio. Não há
correspondência de numeração entre os dois, e não deve haver — uma proposta pode nascer de
qualquer versão de estimativa, e uma estimativa pode nunca virar proposta.

## Timeline e AuditLog

| Fato | Timeline | AuditLog |
| --- | :---: | :---: |
| Estimativa criada | ✅ | ✅ |
| Estimativa aprovada | ✅ | ✅ |
| Estimativa clonada | ✅ | ✅ |
| Rascunho editado | — | ✅ |
| Rascunho removido | — | ✅ |

Criar, aprovar e clonar mudam a conversa comercial. Salvar um rascunho não: cada tecla de
quem está montando o orçamento viraria uma linha na história do cliente, e a história
deixaria de ser legível exatamente onde ela precisa ser.

O que fica de fora continua no AuditLog, que responde outra pergunta — "quem mexeu e o que
mudou". São dois destinos porque são duas perguntas; a timeline não repete o audit.

O evento carrega o contexto do negócio (empresa e contato). Sem ele, a estimativa aprovada
não apareceria na história da empresa que vai receber a proposta — e é lá que a pessoa
procura.
