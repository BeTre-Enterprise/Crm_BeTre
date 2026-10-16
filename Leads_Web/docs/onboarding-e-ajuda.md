# Onboarding e ajuda

Três mecanismos, com papéis distintos:

| Mecanismo | Para quê |
| --- | --- |
| **Tour inicial** (`onboarding`) | os conceitos que exigem sequência: como o menu está organizado, como a busca funciona, como criar sem sair da tela, onde ficam alertas e conta |
| **Tour desta tela** (20 tours de módulo) | o que a tela faz, o que os filtros respondem e o que se faz a partir dela |
| **Central de Ajuda** | reabrir qualquer um dos dois, agrupados pelos mesmos nomes do menu |

Nada bloqueia: todo tour fecha com `Esc` ou pelo botão, e nenhuma funcionalidade depende de
tê-lo visto.

## A regra que o build verifica

Um tour é o único texto do produto que depende da **posição de um elemento no DOM**. Quando a
tela muda e o tour não, ele passa a apontar para o vazio — e o resultado não é um tour
quebrado, é um passo que não abre e uma pessoa que conclui que a ajuda não funciona.

`npm run tours:check` verifica três coisas:

1. Todo `data-tour` citado num passo existe em algum template.
2. Todo `data-tour` escrito num template é usado por algum tour, ou está na lista de âncoras
   reservadas do próprio script. Âncora sem tour é marcação morta que a próxima refatoração
   preserva sem saber por quê.
3. Toda categoria do registro é um grupo do menu (ou `Geral`/`Conta`).

E `tutorial.registry.spec.ts` prende o que o script não vê: o passo de navegação precisa
nomear **todos** os grupos de `MAIN_NAVIGATION`, e o passo da busca precisa citar o atalho que
a busca realmente tem.

Foi assim que estes três textos apareceram desatualizados depois da reorganização:

- o passo de navegação dizia "Operação, Comercial e Administração", nomes que o menu deixou de
  usar;
- o passo da busca dizia "digite" e "/" — a busca virou uma paleta aberta por `Ctrl K`;
- as 17 categorias de tour ainda agrupavam a Central de Ajuda pelos grupos antigos, então a
  pessoa procurava o tutorial da tela onde ela achava que a tela estava.

## O que não é ajuda

Ajuda não conserta interface confusa. Quando um passo precisa explicar **como** clicar em vez
de **por que** existe aquela tela, o defeito é da tela. Dois exemplos desta rodada resolvidos
na interface, e não no texto:

- o botão `Criar` prometia criar qualquer coisa e criava um lead — virou um menu do que a
  sessão pode criar, em vez de um passo de tour explicando o que ele realmente faz;
- os resultados da busca não diziam por que apareciam — passaram a dizer (`matches`), em vez
  de um passo explicando o ranking.

## Progresso e preferência

`betre:tutorials:<id do usuário>` no `localStorage`. A chave é por usuário: trocar de conta na
mesma máquina não mostra o progresso da anterior, e um teste prende isso.

O que fica é apenas progresso de tutorial — nenhum dado de negócio. Numa máquina compartilhada
a entrada do usuário anterior permanece sob a chave dele até o navegador ser limpo; ela não é
lida por outra sessão.

## Escrever ou mudar um tour

O conteúdo vive em `core/tutorials/tutorial.registry.ts`, em português do produto, sem jargão
de implementação. Ao mover ou renomear um elemento com `data-tour`, rode `npm run tours:check`
— ele diz exatamente qual passo ficou órfão.
