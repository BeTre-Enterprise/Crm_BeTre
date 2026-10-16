# Design system operacional

> O contrato canonico de UI/UX — ordem de leitura obrigatoria, vocabulario de status
> (EXISTING/APPROVED/PROPOSED), proibicoes duras e composicoes aprovadas por tela — esta em
> [`design-system-contract.md`](design-system-contract.md), com o catalogo visual em
> [`design-system-visual.html`](design-system-visual.html) e o inventario legivel por maquina em
> [`design-system-manifest.json`](design-system-manifest.json). Este arquivo continua sendo a
> referencia de comportamento; o contrato e quem diz em que ordem ler e o que nao fazer.

A base shared da FE-006 padroniza os componentes usados nas telas de CRM sem criar uma biblioteca separada. Componentes em `src/app/shared` devem ser standalone, reutilizaveis e sem regra de dominio.

## Tokens e acoes

Os tokens vivem em tres camadas, em `src/styles/`:

- `_brand.scss` — primitivos da marca, nunca consumidos direto por componente;
- `_semantic.scss` — papeis de interface (superficie, texto, borda, estado, tipografia,
  espaco, raio, elevacao, movimento, camada, densidade);
- `_components.scss` — tokens de familias especificas (controles, sidebar, avatares,
  pilulas de status).

O guia completo — qual token usar em cada situacao, regra de contraste, escala de
breakpoints e de camadas — esta em [`design-tokens.md`](design-tokens.md).

`npm run tokens:check` falha se um componente declarar cor em hex ou se um par de token
reprovar no contraste WCAG AA.

Botoes devem usar as classes globais:

```html
<button class="ui-button ui-button--primary">Salvar</button>
<button class="ui-button ui-button--secondary">Cancelar</button>
<button class="ui-button ui-button--danger">Desativar</button>
```

## Primitives de formulário

Todos em `src/app/shared/ui/forms/`. São `ControlValueAccessor` que **também leem o
proprio `NgControl`** — a mensagem de erro aparece sozinha, e o formulario nao precisa
mais carregar um `fieldError('campo')` por campo, padrao que se repetia em cada tela e
divergia entre elas.

| Componente      | Uso                                                                                                                           |
| --------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| `FormField`     | Estrutura de rotulo, conteudo, dica e erro. Usado internamente pelos demais; util diretamente quando o controle e customizado |
| `TextField`     | Entrada de uma linha (`text`, `email`, `url`, `tel`, `search`, `password`, `number`, `date`, `datetime-local`)                |
| `TextareaField` | Texto longo                                                                                                                   |
| `SelectField`   | Selecao de valor unico, com lista de `SelectOption`                                                                           |
| `CheckboxField` | Caixa de selecao com rotulo clicavel                                                                                          |

### API comum

| Entrada                                   | Tipo             | Observacao                                                                  |
| ----------------------------------------- | ---------------- | --------------------------------------------------------------------------- |
| `label`                                   | `string`         | Obrigatoria. Tambem compoe a mensagem de erro (`Informe o nome.`)           |
| `controlId`                               | `string`         | Liga `label[for]` ao controle. Gerado quando omitido                        |
| `hint`                                    | `string \| null` | Vira `aria-describedby` enquanto nao ha erro                                |
| `required`                                | `boolean`        | Normalmente desnecessario: o controle detecta `Validators.required` sozinho |
| `readOnly`, `placeholder`, `autocomplete` |                  |                                                                             |

Especificos: `type`/`inputMode`/`maxLength`/`step` em `TextField`; `rows`/`maxLength` em
`TextareaField`; `options`/`emptyLabel`/`preserveUnknownValue` em `SelectField`.

### Comportamento garantido

- **Erro so aparece depois de interacao** (`touched` ou `dirty`). Campo obrigatorio vazio
  e intocado nao acusa nada.
- **Erro da API vence o validador local**: e ele que diz por que o servidor recusou.
- `aria-invalid`, `aria-required` e `aria-describedby` sao ligados automaticamente, e a
  mensagem tem `role="alert"`.
- A linha de feedback tem altura reservada: o formulario nao salta quando o erro aparece.
- `SelectField` **preserva um valor que nao esta mais na lista** (responsavel desligado,
  categoria arquivada) — sem isso, abrir o formulario zeraria o campo ao salvar.
- Estado desabilitado vem do proprio `FormControl`; nao ha `[disabled]` no template.

### Mascaras e formatacao

Ficam no formulario, via `valueChanges`, nao no controle: CNPJ e telefone sao regra
brasileira e nao pertencem a um primitive do Design System.

## Listagens: tabela, filtros e paginacao

`DataTableShell` e `FilterBar` sao a base de toda listagem. Elas compoem as primitives de
feedback — nenhuma tela cria a propria versao de vazio, erro ou carregamento.

### Sem registro nao e o mesmo que sem resultado

`[empty]` diz que a listagem esta vazia; `[filtered]` diz que ha filtro aplicado. Com os
dois, o shell mostra "nenhum resultado para estes filtros" e o slot
`[no-results-actions]` — normalmente um "Limpar filtros". Sem filtro, mostra "nenhum
registro" e o slot `[empty-actions]`, para criar o primeiro.

Tratar os dois casos com o mesmo texto manda o usuario criar um registro que
provavelmente ja existe — ele so nao apareceu porque o filtro estava apertado.

### Ordenacao

`<th app-sortable-header column="name" [sortBy]="sortBy" [sortDir]="sortDir"
(sortChange)="changeSort($event)">Empresa</th>`.

O `aria-sort` fica no proprio `<th>`, onde o leitor de tela procura; a direcao aparece por
seta, nao so por cor; e a alternancia asc/desc vive no componente. Antes cada tabela
repetia `sortDir === 'asc' ? 'desc' : 'asc'` no template, o que inverte a direcao de uma
coluna que sequer estava ordenada.

### Carregamento

O shell usa `Skeleton` — a forma de uma listagem e previsivel, entao o esqueleto evita o
salto de layout e comunica progresso melhor que um spinner.

### Filtros primarios e avancados

O conteudo padrao da `FilterBar` sao os filtros primarios. Os secundarios vao no slot
`[advanced]`, atras de uma divulgacao, com `[hasAdvanced]` e `[activeAdvancedCount]`. Um
bloco alto de filtros empurra a listagem para fora da tela — e e a listagem que a pessoa
veio ver. O contador mantem visivel que existe filtro escondido, e a secao abre sozinha
quando ha filtro avancado ativo.

### Smartphone: cartoes, nao rolagem horizontal

No breakpoint de toque a tabela vira uma lista de cartoes empilhados. Para isso, **cada
`<td>` declara `data-label`** com o nome da coluna — e o rotulo que substitui o cabecalho
quando ele deixa de existir. Celula que ocupa a linha inteira do cartao (identificacao,
acoes) usa `data-label=""`.

Tabelas que ainda nao declaram `data-label` mantem o comportamento anterior, entao a
migracao acontece lista a lista.

## Feedback, status e confirmacao

Vocabulario unico de severidade em `shared/ui/feedback/severity.ts`:
`neutral`, `info`, `success`, `warning`, `danger`. Um sexto nivel criado em uma feature
vira, na pratica, um sexto significado que ninguem mais conhece.

### Qual canal usar

| Canal                 | Quando                                                                               | Componente                                 |
| --------------------- | ------------------------------------------------------------------------------------ | ------------------------------------------ |
| **Erro de campo**     | O problema e do dado que a pessoa digitou                                            | `FormField` (via primitives de formulario) |
| **Mensagem em linha** | O assunto pertence a uma regiao da tela e o usuario precisa dele **enquanto decide** | `InlineMessage`                            |
| **Toast**             | Confirmacao passageira do que **ja aconteceu** e nao exige acao                      | `ToastService`                             |
| **Dialogo**           | A decisao precisa acontecer **antes** de qualquer outra coisa                        | `ConfirmDialog`                            |

Toast nao substitui erro de campo, e aviso que o usuario pode ler no seu tempo nao vira
dialogo.

### Cor nunca e o unico sinal

Todo componente de severidade — `InlineMessage`, `StatusPill`, toast — exibe o **glifo**
da severidade para quem enxerga e anuncia a severidade por **texto** para leitor de tela.
`warning` e `danger` usam `role="alert"`; `info` e `success` usam `role="status"`, porque
anunciar cada confirmacao com prioridade maxima treina o usuario a ignorar o anuncio.

### Confirmacao destrutiva

`ConfirmDialog` recebe `impact` — as consequencias concretas, porque "Tem certeza?" nao
informa nada — e `requireReason` quando a regra de negocio precisa registrar o motivo. Foco,
armadilha de foco, `Escape` e devolucao de foco vem de `OverlayHost` (ver _Shell,
sobreposicoes e navegacao contextual_); o dialogo so escolhe **onde** o foco entra: no botao
de cancelar.

## Shell, sobreposicoes e navegacao contextual

### Uma unica regiao rolavel

O shell (`AppLayout`) tem altura de viewport e `overflow: hidden` em tudo menos
`.app-layout__main`. Duas barras de rolagem na mesma tela fazem a roda do mouse agir sobre
a regiao errada e mandam o teclado para um lugar que o olho nao esta olhando. Uma pagina
nova nao deve criar a propria regiao rolavel: ela cresce e quem rola continua sendo o main.

As excecoes sao deliberadas e locais: o painel de uma sobreposicao rola por dentro (ver
abaixo) e uma tabela larga rola no proprio contentor, nunca a pagina inteira.

### Modal, drawer ou pagina

| Situacao                                                                               | Padrao     | Por que                                                                                                         |
| -------------------------------------------------------------------------------------- | ---------- | --------------------------------------------------------------------------------------------------------------- |
| A decisao precisa acontecer **antes** de qualquer outra coisa e cabe em poucos campos  | **Modal**  | Bloquear e o ponto: confirmar exclusao, mover etapa, informar motivo.                                           |
| O usuario precisa de um contexto lateral **sem perder** a tela de tras                 | **Drawer** | Navegacao principal no celular, painel de notificacao, filtros avancados longos.                                |
| O trabalho tem varios campos, precisa de URL propria, ser recarregado ou compartilhado | **Pagina** | Cadastro e edicao de entidade. Um formulario completo dentro de modal perde o endereco e nao sobrevive a um F5. |

Sinais de que o padrao escolhido esta errado: um modal que rola muito mais do que a altura
da tela quer ser pagina; um drawer que impede qualquer interacao atras quer ser modal; uma
pagina que so existe para confirmar uma acao quer ser modal.

Assistente de varias etapas (`LeadQualificationWizard`) e o caso de fronteira: fica em
sobreposicao enquanto for curto e derivado de um registro que ja esta na tela; passa a
pagina quando ganhar etapas que o usuario precise retomar depois.

### `OverlayHost`

Toda sobreposicao — modal, drawer ou assistente — aplica `appOverlayHost` no elemento raiz,
que normalmente e criado e destruido por um `@if (open)`:

```html
<div class="minha-sobreposicao" role="presentation" appOverlayHost (dismissed)="cancel()">
  <section
    class="minha-sobreposicao__panel"
    role="dialog"
    aria-modal="true"
    aria-labelledby="titulo"
  >
    …
  </section>
</div>
```

A diretiva garante o que cada dialogo antes resolvia de um jeito, ou nao resolvia:

- **o foco entra** na sobreposicao ao abrir;
- **o foco nao escapa**: `Tab` e `Shift+Tab` circulam dentro dela;
- **o foco volta** para quem abriu, ao fechar;
- **`Escape` emite `dismissed`** — quem hospeda decide se fecha, porque um assistente com
  dado nao salvo pode querer confirmar antes.

Sobreposicao que **permanece no DOM** — o drawer de navegacao e o unico caso hoje —
informa o estado por `[appOverlayHostActive]`, porque existir nao significa estar aberta.
Ela tambem precisa sair da ordem de tabulacao quando fechada (`visibility: hidden`): fora
da tela por `transform` ainda e tabulavel, e `Tab` percorreria um menu inteiro que ninguem
ve.

`[appOverlayHostInitialFocus]` escolhe onde o foco entra. O padrao e o primeiro controle,
o que serve para um formulario; `ConfirmDialog` aponta para **Cancelar**, para que um
`Enter` reflexivo nao confirme uma acao destrutiva.

`role="dialog"` e `aria-modal` vao no **painel**, nunca no scrim que cobre a viewport: o
scrim nao e o dialogo, e anuncia-lo como tal inclui a area vazia ao redor no que o leitor
de tela le como conteudo.

### Altura e camadas

O scrim e o painel vem de `src/styles/_overlay.scss`:

```scss
@use 'overlay';

.minha-sobreposicao {
  @include overlay.scrim(var(--space-4));
}

.minha-sobreposicao__panel {
  @include overlay.panel(var(--space-4));
}
```

`panel()` existe porque um painel sem teto de altura, numa tela curta, empurra o rodape —
onde ficam Confirmar e Cancelar — para fora da viewport, **sem barra de rolagem que os
alcance**. O painel rola por dentro; `overscroll-behavior` impede que o fim dessa rolagem
continue rolando a pagina de tras.

Camadas saem da escala `--z-*` (`_semantic.scss`), nunca de um numero avulso. Cada token e
uma faixa: um painel que precisa ficar acima do proprio scrim usa `calc(var(--z-x) + 1)`
em vez de invadir a faixa de cima; dentro de uma sobreposicao que ja criou contexto de
empilhamento, os filhos voltam para `--z-base`. `npm run layers:check` reprova qualquer
`position: fixed` com `z-index` fora da escala.

### 320px

O `body` declara `min-width: 320px` e o shell e verificado nessa largura. A barra lateral
vira drawer em 920px e estreita para 224px entre 920px e 1280px — em um notebook de 1280px,
268px de navegacao que nunca muda e um quinto da largura util. Nenhuma tela deve depender
de rolagem horizontal do documento; tabela larga rola no proprio contentor e, abaixo de
640px, vira cartao (ver _Smartphone: cartoes, nao rolagem horizontal_).

### Estados de carregamento

- `Skeleton` quando a **forma** do que vem e previsivel (lista, cartao de detalhe): evita
  o salto de layout. Respeita `prefers-reduced-motion`.
- `LoadingState` quando a forma nao e previsivel.
- Barra global (`GlobalLoadingService`) so quando a espera bloqueia o app inteiro.

### Status de dominio

Cada dominio tem o proprio badge (`LeadStatusBadge`, `ProposalStatusBadge`, …) que traduz
o status de negocio para rotulo e tom, e delega a apresentacao a `StatusPill`. **Telas nao
reimplementam essa traducao**: quando a lista tambem precisa do rotulo (para busca, por
exemplo), a traducao e extraida para uma funcao do proprio dominio e reusada pelos dois.

## Componentes

O catalogo com a API de cada primitive — entradas, saidas, slots, garantias de
acessibilidade e regras de microcopy — esta em
[`design-system-catalog.md`](design-system-catalog.md). `npm run ds:check` reprova quando
um primitive de `shared/ui` nao esta la, ou quando o catalogo cita um que nao existe mais.

Antes de escrever um componente novo dentro de uma feature, procure no catalogo. Um
equivalente fora do Design System precisa de justificativa explicita no PR.

## Direcao visual

O CRM deve parecer um produto interno da BeTre: operacional e claro, com densidade
moderada para uso diario, superficies limpas, bordas discretas e acentos da marca para
destaque — sem linguagem de landing page. Desktop e o uso principal; notebook, tablet e
celular precisam funcionar, nao apenas caber.

## Paginas de detalhe

- cabecalho forte com a entidade, o status e as acoes principais;
- resumo compacto com os campos que decidem a proxima acao;
- abas quando houver contexto relacionado;
- timeline, notas e anexos pelos componentes de `shared/entity-context`;
- acao sensivel sempre com confirmacao.

## Estados obrigatorios

Toda tela critica cobre os seis: carregando, vazio, erro de API, `403` sem permissao,
resultado da acao por toast e conflito `409` com mensagem que explique o que aconteceu.
Faltar um deles nao aparece em teste feliz — aparece para o usuario, em producao, como
tela em branco.

Erro de API vira mensagem pelo `FormErrorMapper`; tela nenhuma interpreta o formato de erro
por conta propria.

## Pipes e permissoes

Pipes:

- `money`
- `dateTime`
- `statusLabel`

Diretiva:

```html
<button *appCan="'opportunities.write'">Editar</button>
<button *appCan="'opportunities.move-stage'">Mover etapa</button>
<button *appCan="['proposals.write', 'proposals.send']">Enviar proposta</button>
```

A diretiva pergunta pela capability da acao, nunca pelo papel de quem esta olhando: papel
responde "quem e voce", e as duas perguntas deixaram de ter a mesma resposta quando o
backend passou a autorizar por capability. Um template que escreve `'canWrite'` decide
sozinho o que "escrever" significa, e erra assim que uma acao ganha permissao propria —
foi assim que "Excluir oportunidade" apareceu para quem so tinha `opportunities.write`.

`appCanElse` recebe o template do estado somente-leitura. Prefira isso a esconder quando o
contexto continua fazendo sentido sem a acao: sumir com um bloco inteiro faz o usuario
procurar o que nao existe.

```html
<button *appCan="'notes.write'; else readonly">Adicionar nota</button>
<ng-template #readonly>
  <p class="entity-notes__readonly">Registrar nota interna nao faz parte do seu acesso.</p>
</ng-template>
```

Use a diretiva para visibilidade de UI. **A autorizacao real continua no backend**: botao
escondido nao e controle de acesso.

Dropdown para relacionamento, nunca campo de GUID cru para usuario, empresa, contato ou
etapa. Botao primario fica desabilitado durante o envio; cancelar volta para a tela
anterior ou para o detalhe relacionado.

## Padrao de listagem

Telas futuras devem seguir a composicao:

```html
<app-page-header title="Leads">
  <button actions class="ui-button ui-button--primary">Novo lead</button>
</app-page-header>

<app-data-table-shell [loading]="loading" [empty]="items.length === 0" [totalItems]="total">
  <app-filter-bar filters (submitted)="search()" (cleared)="clearFilters()">
    <!-- campos de filtro -->
  </app-filter-bar>

  <table table>
    <!-- linhas -->
  </table>
</app-data-table-shell>
```

## Convencoes

- Shared components nao devem chamar API nem conhecer entidades do CRM.
- Estados vazios devem explicar o estado e sugerir acao quando fizer sentido.
- Acoes destrutivas ou sensiveis devem usar `ConfirmDialog`.
- Qualquer sobreposicao deve aplicar `appOverlayHost` e os mixins de `styles/_overlay.scss`.
- `z-index` de elemento `position: fixed` deve sair da escala `--z-*`.
- Valores monetarios e datas devem usar `MoneyValue`, `DateTimeValue` ou os pipes equivalentes.
- Filtros e paginacao devem continuar preparados para query params.
