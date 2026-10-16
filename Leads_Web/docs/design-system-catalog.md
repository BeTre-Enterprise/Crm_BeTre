# Catalogo de componentes — `shared/ui`

Referencia de API dos primitives do Design System BeTre. As **decisoes** (quando usar cada
canal de feedback, como uma listagem se comporta, o padrao de sobreposicao) estao em
`docs/design-system.md`; os **tokens**, em `docs/design-tokens.md`. Este arquivo responde a
outra pergunta: _o que existe, o que recebe e o que garante_.

`npm run ds:check` reprova quando um primitive de `src/app/shared/ui` nao esta aqui, ou
quando uma entrada aqui aponta para um componente que nao existe mais. O catalogo nao pode
envelhecer em silencio.

## Como usar

- Import sempre pelo alias: `import { TextField } from '@shared/ui/forms/text-field/text-field';`.
  Caminho relativo para fora da propria pasta (`../../../shared/...`) nao passa no lint.
- Nome do arquivo em kebab-case, classe em PascalCase, seletor com prefixo `app-`.
  Diretiva usa prefixo `app` em camelCase (`appOverlayHost`, `appCan`).
- Componente de `shared/ui` **nao chama API nem conhece entidade do CRM**. Quando o
  primitive precisa de dado de dominio, ele recebe por `input` — quem busca e a feature.
- Antes de criar um componente novo em uma feature, procure aqui. Um equivalente fora do
  DS precisa de justificativa no PR (ver checklist em `.github/pull_request_template.md`).

## Temas e responsividade

Todo primitive e verificado nos dois temas: as cores saem de tokens semanticos e
`npm run tokens:check` reprova hex fora de `src/styles` e par de token abaixo do minimo
WCAG AA. Nenhum componente precisa de regra propria para Dark ou Light.

Abaixo de 640px as listagens viram cartao (`DataTableShell`), as sobreposicoes rolam por
dentro e a barra lateral vira drawer. Componente novo nao pode depender de rolagem
horizontal do documento.

---

## Estrutura de pagina

### `app-page-header`

Titulo da tela, contexto curto e acoes primarias.

| Entrada       | Tipo     | Padrao | Observacao                  |
| ------------- | -------- | ------ | --------------------------- |
| `title`       | `string` | —      | obrigatorio                 |
| `eyebrow`     | `string` | `''`   | categoria acima do titulo   |
| `description` | `string` | `''`   | uma frase, nao um paragrafo |

Slot `[actions]` para os botoes da tela.

```html
<app-page-header eyebrow="CRM" title="Oportunidades" description="Pipeline comercial.">
  <div actions>
    <a class="ui-button ui-button--primary" routerLink="new">Nova oportunidade</a>
  </div>
</app-page-header>
```

**Acessibilidade:** o titulo vira o `<h1>` da tela. Uma pagina nao deve declarar outro.

### `app-breadcrumbs`

Trilha derivada da rota ativa. Sem entradas: le a arvore de rotas.

### `app-entity-tabs`

Faixa de secoes de uma tela de detalhe (Conta 360, Contato 360, Oportunidade 360).

| Entrada        | Tipo                       | Padrao      |
| -------------- | -------------------------- | ----------- |
| `tabs`         | `readonly EntityTabItem[]` | obrigatorio |
| `active`       | `string`                   | `''`        |
| `ariaLabel`    | `string`                   | `'Secoes'`  |
| `activeChange` | `EventEmitter<string>`     | saida       |

A tela diz quais secoes existem; a faixa cuida de `role="tablist"`, `aria-selected`, ordem de
tabulacao e navegacao por seta, Home e End. **Nao escreva a faixa de abas dentro da feature**:
cada copia recomeca o acordo sobre foco e teclado, e a que for corrigida primeiro deixa as
outras para tras. Cada dominio expoe o proprio wrapper com a sua lista de secoes (o das
empresas, o dos contatos), e o wrapper so traduz o id da aba para o tipo da tela.

---

## Listagem

### `app-description-list` / `app-description-item`

Pares rotulo/valor de um registro ("Criado em / 29/08/2026", "Status / Ativo").

| Entrada  | Tipo                  | Padrao      |
| -------- | --------------------- | ----------- |
| `layout` | `'grid' \| 'stack'`   | `'grid'`    |
| `label`  | `string` (no item)    | obrigatorio |

**Nao confunda com `KpiCard`.** KPI e numero que muda e merece peso visual; "Nome" nao e KPI. A
confusao tinha custo real: o detalhe de usuario repetia em quatro cartoes grandes exatamente o
que o cabecalho logo acima ja dizia.

A marcacao e `<dl>` com `<dt>`/`<dd>` — e o que faz um leitor de tela anunciar "Criado em,
29/08/2026" como um par, e nao dois textos soltos. O valor e projetado, entao comporta texto,
selo ou componente inteiro.

---

### `app-date-field`

Campo de data com o calendario do proprio Design System.

| Entrada     | Tipo             | Padrao      |
| ----------- | ---------------- | ----------- |
| `label`     | `string`         | obrigatorio |
| `controlId` | `string`         | gerado      |
| `hint`      | `string \| null` | `null`      |
| `error`     | `string \| null` | `null`      |
| `min`/`max` | `string \| null` | `null`      |

Mesmo motivo do `app-listbox`, e o problema era o mesmo: o `<input type="date">` delega o
calendario ao navegador, que o desenha com a cara do sistema operacional — a ultima superficie
do produto que nao obedecia aos tokens.

O `<input>` **continua** `type="date"`: digitacao com mascara, validacao e formato pela locale
seguem nativos, e o celular continua abrindo o teclado certo. O que sai e apenas o icone que
abriria o calendario do navegador, substituido por um botao que abre o nosso.

Teclado conforme o padrao APG de grade de datas: seta anda um dia, PageUp/PageDown trocam de
mes, Home/End vao para as pontas da semana, Enter escolhe, Escape fecha. A grade inteira e um
alvo de tabulacao e a celula ativa e anunciada por `aria-activedescendant` — uma tabulacao por
dia custaria 42 para atravessar um mes.

O valor trafega como `yyyy-mm-dd`, o mesmo do input nativo: sem conversao de fuso no caminho,
que e onde datas andam um dia para tras. "Hoje" sai da preferencia do usuario, igual aos pipes.

**Nao use `app-text-field type="date"`** — o `ds:duplication` nao pega isso, mas o calendario
volta a ser o do sistema operacional.

---

### `app-meter`

Medidor de proporcao: uma trilha e o valor em texto ao lado. Probabilidade de fechamento, score
de lead, consumo de orcamento.

| Entrada   | Tipo                     | Padrao      |
| --------- | ------------------------ | ----------- |
| `percent` | `number` (0-100)         | obrigatorio |
| `label`   | `string`                 | obrigatorio |
| `width`   | `'compact' \| 'full'`    | `'compact'` |

A trilha e **decorativa** (`aria-hidden`), nao `role="progressbar"`. O valor ja esta no texto ao
lado; marcar os dois faria o mesmo numero ser anunciado duas vezes. `label` e o que da sentido ao
numero para quem so ouve — "85%" sozinho nao informa nada. Valores fora de 0-100 sao presos ao
limite, nao deixados vazar da trilha.

---

### `app-filter-chips`

Faixa de recortes de uma listagem ("Fila completa / Novos / Para qualificar", "Todas / Abertas /
Ganhas / Perdidas").

| Entrada        | Tipo                       | Padrao      |
| -------------- | -------------------------- | ----------- |
| `chips`        | `readonly FilterChipItem[]` | obrigatorio |
| `active`       | `string`                   | `''`        |
| `ariaLabel`    | `string`                   | obrigatorio |
| `activeChange` | `EventEmitter<string>`     | saida       |

**Nao confunda com `app-entity-tabs`.** Aquele e `role="tablist"`, para as secoes de uma tela de
detalhe: existe um painel por aba. Aqui nao ha painel — ha uma lista que muda de conteudo, e as
opcoes sao mutuamente exclusivas. Por isso a semantica e `role="radiogroup"` com `aria-checked`,
e nao aba. As versoes manuais que este componente substitui erravam justamente isso: uma usava
`aria-current` (que descreve localizacao de navegacao, nao selecao de filtro) e a outra nao
expunha estado nenhum, deixando o recorte ativo visivel apenas como classe de CSS.

Teclado conforme o padrao de radiogroup: seta move **e** seleciona, Home e End vao para as
pontas, e so a opcao ativa entra na ordem de tabulacao.

`hint` vira `title` quando o rotulo sozinho nao distingue os recortes; `count` mostra a contagem
do recorte quando o numero ajuda a escolher antes de clicar.

---

### `app-data-table-shell`

Casca de listagem: barra de filtros, tabela projetada, estados e paginacao. O
comportamento completo esta em `docs/design-system.md` (_Listagens_).

| Entrada                               | Tipo                         | Padrao         | Observacao                               |
| ------------------------------------- | ---------------------------- | -------------- | ---------------------------------------- |
| `loading`                             | `boolean`                    | `false`        | mostra esqueleto e marca `aria-busy`     |
| `empty`                               | `boolean`                    | `false`        |                                          |
| `filtered`                            | `boolean`                    | `false`        | separa "sem registro" de "sem resultado" |
| `errorMessage`                        | `string`                     | `''`           |                                          |
| `emptyTitle` / `emptyMessage`         | `string`                     | textos padrao  | quando nao ha registro algum             |
| `noResultsTitle` / `noResultsMessage` | `string`                     | textos padrao  | quando o filtro e que aperta             |
| `totalItems`                          | `number \| null`             | `null`         |                                          |
| `page` / `pageSize`                   | `number`                     | `1` / `20`     |                                          |
| `sortBy` / `sortDir`                  | `string` / `'asc' \| 'desc'` | `''` / `'asc'` |                                          |
| `skeletonRows`                        | `number`                     | `6`            |                                          |

| Saida        | Tipo            |
| ------------ | --------------- |
| `pageChange` | `number`        |
| `sortChange` | `DataTableSort` |

Slots: `[filters]`, `[table]`, `[empty-actions]`, `[no-results-actions]`.

**Acessibilidade:** a regiao rolavel da tabela e um `role="region"` com rotulo; a paginacao
e uma `<nav>` rotulada; cada `<td>` declara `data-label` para o modo cartao.

### `th[app-sortable-header]`

Cabecalho ordenavel. E uma diretiva de `<th>` para que `aria-sort` fique na celula, que e
onde o leitor de tela procura.

| Entrada   | Tipo              | Padrao      |
| --------- | ----------------- | ----------- |
| `column`  | `string`          | obrigatorio |
| `sortBy`  | `string`          | `''`        |
| `sortDir` | `'asc' \| 'desc'` | `'asc'`     |

Saida `sortChange: DataTableSort`. Coluna nova comeca **crescente**; so a coluna ja
ordenada inverte. O indicador e um glifo (`↑`/`↓`), nunca so cor.

### `app-filter-bar`

Contorno dos filtros, com area avancada opcional.

| Entrada               | Tipo      | Padrao                |
| --------------------- | --------- | --------------------- |
| `hasAdvanced`         | `boolean` | `false`               |
| `advancedLabel`       | `string`  | `'Filtros avançados'` |
| `activeAdvancedCount` | `number`  | `0`                   |

Saidas `submitted` e `cleared`. Com filtro avancado ativo a area abre sozinha — filtro que
o usuario nao ve e filtro que ele nao entende por que a lista esta vazia.

---

## Formulario

### `app-form-field`

Contorno de um campo: rotulo, dica, erro e as ligacoes de `aria`. Use quando o controle e
proprio da tela; para os casos comuns prefira os campos abaixo, que ja embrulham este.

| Entrada     | Tipo             | Padrao      |
| ----------- | ---------------- | ----------- |
| `label`     | `string`         | obrigatorio |
| `controlId` | `string`         | gerado      |
| `hint`      | `string \| null` | `null`      |
| `error`     | `string \| null` | `null`      |
| `required`  | `boolean`        | `false`     |
| `hideLabel` | `boolean`        | `false`     |

Os campos abaixo aceitam ainda `placeholder`, `readOnly`, `autocomplete` e `error`.

### `app-text-field`, `app-textarea-field`, `app-select-field`, `app-checkbox-field`

`ControlValueAccessor` sobre `FormField`. Todos aceitam as entradas de `FormField` mais:

| Componente           | Entrada                | Tipo                       | Padrao        |
| -------------------- | ---------------------- | -------------------------- | ------------- |
| `app-text-field`     | `type`                 | `TextFieldType`            | `'text'`      |
|                      | `inputMode`            | `string \| null`           | `null`        |
|                      | `maxLength`            | `number \| null`           | `null`        |
|                      | `step`                 | `string \| null`           | `null`        |
|                      | `min`                  | `string \| number \| null` | `null`        |
|                      | `max`                  | `string \| number \| null` | `null`        |
| `app-textarea-field` | `rows`                 | `number`                   | `4`           |
|                      | `maxLength`            | `number \| null`           | `null`        |
| `app-select-field`   | `options`              | `readonly SelectOption[]`  | obrigatorio   |
|                      | `emptyLabel`           | `string \| null`           | `'Selecione'` |
|                      | `preserveUnknownValue` | `boolean`                  | `true`        |
|                      | `unknownValueLabel`    | `string`                   | texto padrao  |

**Garantias:** a mensagem de erro sai dos validadores do proprio `FormControl` — a tela nao
carrega um `fieldError('nome')` por campo; ela so aparece depois de `touched`;
`aria-invalid` e `aria-describedby` acompanham o estado; `required` no `Validators` marca o
rotulo sozinho.

`error` cobre o que o campo nao tem como descobrir: validacao cruzada entre campos
("os e-mails precisam ser iguais") e erro de campo devolvido pela API. Tem precedencia
sobre a mensagem derivada e aparece assim que e informado.
`preserveUnknownValue` mantem visivel o valor de um registro antigo cuja opcao foi
desativada — sem isso, abrir e salvar um cadastro apagaria o campo em silencio.

```html
<app-text-field label="Nome" formControlName="name" hint="Como aparece nas propostas." />
```

### `app-listbox`

Menu de selecao proprio, usado por dentro do `app-select-field`. **Tela nao importa este
componente direto** — use `app-select-field`, que traz rotulo, dica, erro e o contrato de
`ControlValueAccessor`. Ele existe separado porque a mesma fundacao serve depois para
combobox e selecao multipla sem reescrever teclado e acessibilidade.

Existe porque a lista aberta do `<select>` nativo e desenhada pelo sistema operacional e
nao aceita token nenhum: o controle fechado seguia o CRM e o menu aberto aparecia com a
cara do Windows.

| Entrada       | Tipo                      | Padrao        |
| ------------- | ------------------------- | ------------- |
| `options`     | `readonly SelectOption[]` | obrigatorio   |
| `value`       | `string \| null`          | `null`        |
| `controlId`   | `string`                  | obrigatorio   |
| `placeholder` | `string \| null`          | `'Selecione'` |
| `disabled`    | `boolean`                 | `false`       |
| `invalid`     | `boolean`                 | `false`       |
| `required`    | `boolean`                 | `false`       |
| `describedBy` | `string \| null`          | `null`        |
| `ariaLabel`   | `string \| null`          | `null`        |

Saidas: `valueChange` (valor escolhido) e `touched` (menu fechado — e quando o campo foi
visitado).

**Teclado:** setas navegam, Home/End vao aos extremos, Enter/Espaco escolhem, Escape fecha
e devolve o foco ao gatilho, Tab fecha e segue. Com o menu fechado, digitar uma letra
escolhe direto, como no nativo. Lista com 8 ou mais opcoes ganha campo de busca, e ai o
foco vai para ele.

**Semantica:** `role="combobox"` no gatilho com `aria-expanded` e `aria-controls`; a opcao
ativa e anunciada por `aria-activedescendant`, sem mover o foco. Selecionado tem marca de
verificacao e texto para leitor de tela, nunca so cor. Opcao desativada leva
`aria-disabled` e continua legivel.

**Posicionamento:** abre embaixo com 6px de folga e vira para cima quando nao cabe. Usa
coordenada de viewport (`position: fixed`, camada `--z-overlay`) porque o campo pode estar
dentro de um container com `overflow: auto`, onde um menu absoluto seria recortado.

### `app-money-input`

Entrada monetaria com mascara.

| Entrada     | Tipo               | Padrao    |
| ----------- | ------------------ | --------- |
| `currency`  | `string`           | `'BRL'`   |
| `sign`      | `'' \| '+' \| '-'` | `''`      |
| `minimum`   | `number`           | `0`       |
| `ariaLabel` | `string`           | `'Valor'` |

### `app-currency-select`, `app-owner-select`

Selects de vocabulario comum. `app-owner-select` aceita `id`, `label`, `emptyLabel`,
`includeEmpty` e `hint`.

### `app-rich-text-editor`

Editor de conteudo formatado (`id`, `placeholder`). O texto renderizado sai por
`app-rich-content`, que sanitiza.

### `app-form-error-summary`

Resumo no topo do formulario (`title`, `errors`), para o erro que nao pertence a um campo
so. Um erro de campo continua no campo.

---

## Feedback, estado e status

Qual canal usar esta em `docs/design-system.md` (_Qual canal usar_). Em resumo: decisao
antes de tudo → dialogo; aviso que o usuario le no seu tempo → mensagem em linha;
confirmacao do que ja aconteceu → toast.

### `app-inline-message`

| Entrada    | Tipo             | Padrao   |
| ---------- | ---------------- | -------- |
| `severity` | `Severity`       | `'info'` |
| `title`    | `string \| null` | `null`   |
| `message`  | `string \| null` | `null`   |

Severidade tambem vira glifo e texto para leitor de tela — cor nunca e o unico sinal.

### `app-skeleton`

`width` (`'100%'`) e `height` (`'1rem'`). Use quando a **forma** do que vem e previsivel;
respeita `prefers-reduced-motion`.

### `app-empty-state`, `app-error-state`, `app-loading-state`

| Componente          | Entradas                            |
| ------------------- | ----------------------------------- |
| `app-empty-state`   | `title`, `message`, slot `[action]` |
| `app-error-state`   | `title`, `message`, slot `[action]` |
| `app-loading-state` | `message`                           |

Vazio nao e uma coisa so; sao tres, e usar o componente errado polui a tela ou esconde a
saida:

1. **`EmptyState`** — a regiao existe **para** aquela lista: a listagem da tela, uma aba,
   um painel de pagina inteira. Ilustracao, titulo, explicacao e slot `[action]`.
2. **`InlineMessage severity="info"`** — painel compacto (cartao de dashboard, editor
   embutido, secao de formulario). A ilustracao do `EmptyState` ali ocuparia mais espaco
   do que o conteudo ocuparia.
3. **Texto de apoio do proprio controle** — hint abaixo de um `select` sem opcoes, aviso
   dentro de um popover de filtro. Nao e estado vazio de regiao: e o controle explicando
   por que nao tem o que oferecer.

### `app-status-pill`

| Entrada | Tipo             | Padrao      |
| ------- | ---------------- | ----------- |
| `label` | `string`         | obrigatorio |
| `tone`  | `StatusPillTone` | `'muted'`   |

**Telas nao usam `StatusPill` direto para status de dominio.** Cada dominio tem o proprio
badge (`LeadStatusBadge`, `ProposalStatusBadge`, …) que traduz o status de negocio para
rotulo e tom e delega a apresentacao aqui. Um `StatusPill` solto numa tela e o comeco de
uma segunda traducao do mesmo status.

### `app-confirm-dialog`

| Entrada                      | Tipo                        | Padrao                       |
| ---------------------------- | --------------------------- | ---------------------------- |
| `open`                       | `boolean`                   | `false`                      |
| `title` / `message`          | `string`                    | textos padrao                |
| `confirmText` / `cancelText` | `string`                    | `'Confirmar'` / `'Cancelar'` |
| `tone`                       | `'default' \| 'danger'`     | `'default'`                  |
| `impact`                     | `readonly string[] \| null` | `null`                       |
| `requireReason`              | `boolean`                   | `false`                      |
| `reasonLabel` / `reasonHint` | `string` / `string \| null` | `'Motivo'` / `null`          |

Saidas: `confirmed: string` (o motivo, quando exigido) e `cancelled`.

### `app-toast-viewport`, `app-global-loading`, `app-concurrency-conflict-prompt`

Singletons montados no shell (`app.html`). Nenhuma tela os instancia: fala-se com eles pelo
`ToastService`, `GlobalLoadingService` e `ConcurrencyConflictService`.

---

## Sobreposicao

### `[appOverlayHost]`

Foco de entrada, armadilha de `Tab`, devolucao de foco e `Escape` para qualquer
sobreposicao. Contrato completo em `docs/design-system.md`.

| Entrada        | Alias                        | Tipo                  | Padrao |
| -------------- | ---------------------------- | --------------------- | ------ |
| `initialFocus` | `appOverlayHostInitialFocus` | `HTMLElement \| null` | `null` |
| `active`       | `appOverlayHostActive`       | `boolean`             | `true` |

Saida `dismissed` — emitida no `Escape`; quem hospeda decide se fecha.

Estilos vem dos mixins de `src/styles/_overlay.scss` (`scrim()` e `panel()`).

---

## Identidade e valores

### `app-action-button`

Acao com rotulo e variantes de contexto (`link`, `ariaLabel`, `label`, `tone`, `variant`,
`type`, `disabled`; saida `pressed`). Use para a acao **dentro de uma linha de tabela ou de
um cartao**, onde o alvo precisa de rotulo acessivel proprio (`'Abrir oportunidade X'`).

Para acao de formulario ou de cabecalho de pagina, use `<button class="ui-button">` /
`<a class="ui-button">` com os modificadores `--primary`, `--secondary`, `--ghost` e
`--danger`: sao a mesma linguagem visual, sem um componente no meio para um `<button>`.

### `app-entity-avatar`, `app-owner-avatar`

| Componente          | Entradas                                                                          |
| ------------------- | --------------------------------------------------------------------------------- |
| `app-entity-avatar` | `initials`, `label`, `tone`, `size`                                               |
| `app-owner-avatar`  | `ownerId`, `label`, `initials`, `email`, `roles`, `emptyLabel`, `floatingTooltip` |

### `app-money-value`, `app-date-time-value`

| Componente            | Entradas                                         |
| --------------------- | ------------------------------------------------ |
| `app-money-value`     | `value`, `currency` (`'BRL'`), `sign` (`'none'`) |
| `app-date-time-value` | `value`                                          |

Valor monetario e data **nunca** sao formatados na tela: fuso, moeda e sinal ficam em um
lugar so.

### `app-rich-content`

Renderiza conteudo formatado ja sanitizado (`content`).

### `app-betre-logo`

`showWordmark` (`true`) e `tone` (`'light' | 'dark'`).

---

## Shell

`app-header`, `app-sidebar` e `app-tutorial-hub` compoem o `AppLayout` e nao sao usados
fora dele. `app-header` emite `menuToggle`; `app-sidebar` recebe `collapsed` e emite
`collapseToggle`.

---

## Plano de migracao incremental

O CRM foi escrito antes do Design System, entao parte das telas ainda tem marcacao a mao.
Duas verificacoes seguram a fronteira:

- `npm run ds:duplication` — `.form-alert` a mao esta **proibido** em qualquer arquivo
  (`FormErrorSummary` faz o mesmo, com semantica). Campo escrito a mao (`.ui-field` /
  `.ui-field-error` fora de `shared/ui`) tem uma **lista congelada** em
  `tools/check-ds-duplication.mjs`: sao os arquivos que ja estavam assim. Arquivo novo nao
  entra, e migrar um arquivo exige tira-lo da lista — a verificacao tambem reprova quando
  a lista cita um arquivo que ja foi migrado.
- `npm run ds:check` — o catalogo acompanha o codigo.

Ou seja: a divida existente esta medida e nao cresce. Cada Issue que encosta em uma dessas
telas migra os campos daquele arquivo e apaga a linha correspondente. O que um campo a mao
perde, e que a migracao devolve: `aria-describedby`, `role="alert"` no erro, marcacao de
obrigatorio derivada do `Validators`, altura reservada para a mensagem (sem salto de
layout) e uma mensagem de erro so, vinda de `resolveFieldError`, em vez de um
`fieldError()` reescrito por tela.

Ja migrados nesta rodada: os cinco `form-alert` do repositorio e os campos de
`admin-users/user-form`.

## Microcopy

O Key Verbal BeTre e **proximo e profissional**: direto, sem infantilizar, tecnico so
quando o termo tecnico e o certo.

- **Rotulo de acao diz o que vai acontecer**, no infinitivo: "Marcar como perdida", nao
  "OK". Em cabecalho ordenavel, "Ordenar crescente" — o proximo estado, nao o atual.
- **Erro diz o que fazer.** "Informe o motivo da perda", nao "Campo invalido". Quando a
  causa e do servidor e o usuario nao pode agir, diga isso: "Tente novamente em instantes."
- **Estado vazio explica o estado e sugere a saida.** "Nenhum resultado para estes filtros"
  - "Remova ou afrouxe um filtro" — nunca mandar criar um registro que provavelmente ja
    existe.
- **Confirmacao destrutiva descreve a consequencia.** "Tem certeza?" nao informa nada; o
  `impact` do `ConfirmDialog` existe para a frase que informa.
- **Sem exclamacao, sem emoji, sem "Ops".** Sem tratar o usuario por "voce" duas vezes na
  mesma frase.
- **Sem jargao interno.** "Oportunidade" e "proposta" sao do negocio do cliente; "payload",
  "endpoint" e "flag" nao aparecem em texto de tela.
- **Portugues do Brasil, sempre.** Rotulo no singular quando descreve um item, no plural
  quando descreve a colecao.
