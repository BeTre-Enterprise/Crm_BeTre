# Desempenho de carregamento

Critérios concretos para o que o navegador precisa baixar antes de a primeira tela existir, e
o registro de como chegamos aos números atuais. Não é um plano de otimização contínua: é o
piso que impede regressão grosseira.

## Onde estamos

Medido com `npm run build` (produção), em 2026-08.

|                                         | Antes             | Depois        |
| --------------------------------------- | ----------------- | ------------- |
| Pacote inicial (bruto)                  | 590.79 kB         | **465.66 kB** |
| Pacote inicial (transferência estimada) | 134.38 kB         | **124.15 kB** |
| Cliente gerado no pacote inicial        | 696.8 kB de fonte | **29.2 kB**   |

O corte de 125 kB não veio de minificar nada: veio de tirar do arranque código que só as
telas internas usam.

## O que estava acontecendo

O sino de notificações mora no cabeçalho, então o `NotificationsService` carrega no arranque.
Ele importava `ApiApiService` **do barril** `@core/api/generated`. Um `import` de valor a
partir do barril traz o módulo inteiro, e cada serviço gerado é `@Injectable({providedIn:
'root'})` com atribuição estática — o empacotador não consegue descartá-los. Resultado: os 52
serviços gerados viravam um único pedaço compartilhado, e esse pedaço entrava no pacote
inicial por causa de um sino.

Resolver isso teve duas partes:

1. **Importar o serviço, não o barril.** `@core/api/generated/services/api-api.service` em vez
   de `@core/api/generated`. Sozinho, isso levou o inicial de 586.84 kB para 526.00 kB.
2. **Separar as notificações do serviço genérico.** Sem tag no contrato da época, o gerador jogava a
   operação no serviço genérico `ApiApiService` — 235 métodos, 188 kB, que é uma classe e
   portanto indivisível. Com `tags: [Notifications]`, elas viraram um `NotificationsApiService`
   de 12 kB, e o serviço genérico saiu do arranque: 526.00 kB → 465.66 kB.

Uma tentativa anterior de resolver isso só com `tags` não teve efeito, e agora se entende por
quê: enquanto o barril estava sendo importado, a tag não mudava nada — tudo vinha junto de
qualquer jeito.

### A regra que fica

**Nunca importe valor do barril `@core/api/generated`.** Importe o serviço específico. O
barril continua servindo para tipos (`import type`), que são apagados na compilação.

E, no contrato: **operação sem `tag` cai no `ApiApiService`**. Se uma rota nova for usada por
código que carrega no arranque, ela precisa de tag própria.

## Budgets

Em `angular.json`, configuração de produção:

| Budget              | Aviso  | Erro   |
| ------------------- | ------ | ------ |
| `initial`           | 500 kB | 560 kB |
| `anyComponentStyle` | 10 kB  | 14 kB  |

Os números não são redondos por acaso:

- **Aviso em 500 kB** deixa ~34 kB de folga sobre os 465.66 kB atuais — cabe crescimento normal
  de funcionalidade sem alarme a cada PR.
- **Erro em 560 kB** é o que barra regressão grosseira. A que acabou de ser corrigida custava
  125 kB; com o erro em 560 kB ela teria quebrado o build em vez de virar um aviso que todo
  mundo aprendeu a rolar para baixo. O valor anterior era 1 MB — mais que o dobro do tamanho
  real, ou seja, nunca dispararia.
- **Estilo de componente em 10 kB** acomoda a maior folha legítima do projeto
  (`opportunities-board.scss`, 8.36 kB, três breakpoints) sem esconder uma que dobre de
  tamanho. O aviso anterior, em 8 kB, vivia disparando por 360 bytes: um alarme permanentemente
  ligado é um alarme que ninguém lê.

## Requisições: a última vence

Telas de lista recarregavam assinando uma busca nova a cada mudança de filtro, página ou
ordenação, **sem encerrar a anterior**. Duas respostas em voo não têm ordem garantida: trocar
o filtro e trocar de novo antes da primeira voltar podia deixar a lista mostrando o resultado
do filtro abandonado, com os campos preenchidos com o novo. Não aparece em teste manual
tranquilo; aparece em quem digita rápido e em conexão ruim.

`shared/utils/latest-request.ts` encapsula o `switchMap` que resolve isso, e tem teste do caso
exato — a primeira resposta chegando depois da segunda.

Aplicado nas rotas que a Issue prioriza: **Leads**, **Oportunidades** e **Pipeline**. As demais
telas de lista seguem o padrão antigo e migram conforme forem tocadas; a busca global já
cancelava por conta própria (`debounceTime` + `distinctUntilChanged` + `switchMap`).

## O que já estava certo

- Todas as rotas de funcionalidade são `loadComponent` — nada de tela entra no pacote inicial.
- A gaveta de criação rápida e a paleta de comandos são `@defer`: só existem depois que alguém
  as abre.
- Nenhum `mergeMap`/`concatMap` em telas de busca, que é como cascata e resposta duplicada
  costumam nascer.

## Como medir de novo

```bash
npm run build          # tabela de chunks e budgets
npx ng build --source-map
```

Com os source maps, `sources`/`sourcesContent` dos `.map` dos chunks iniciais dizem **de onde**
vem o peso, por arquivo e por área — que é como as duas causas acima foram encontradas. Sem
isso, a tabela do build mostra tamanhos com nomes de hash e não se sabe o que cortar.
