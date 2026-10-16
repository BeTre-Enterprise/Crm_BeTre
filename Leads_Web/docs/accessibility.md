# Acessibilidade

O que foi auditado, o que foi corrigido, o que ficou de fora e por quê. Complementa
`docs/design-tokens.md` (contraste dos tokens) e `docs/e2e.md` (como rodar a suíte).

## O que o gate verifica sozinho

`test/e2e/specs/accessibility.spec.ts` roda o axe-core contra a aplicação real — Login, Painel,
Leads, Oportunidades, Pipeline e Atividades — com as regras `wcag2a`, `wcag2aa`, `wcag21a`,
`wcag21aa` e `wcag22aa`.

Falham o cenário apenas as violações de impacto **critical** ou **serious**. As `moderate` e
`minor` aparecem no relatório e viram revisão; não quebram build. Um scanner que reprova por
qualquer coisa é desligado na primeira semana.

**O scanner não é prova de acessibilidade.** Ele acha o que dá para achar sozinho: contraste,
nome acessível ausente, papel inválido, ordem de heading. Teclado, foco e o que um leitor de
tela realmente anuncia continuam sendo revisão humana — e é o que está registrado abaixo.

```bash
npm run e2e:a11y
```

Rode a acessibilidade depois do gate crítico. São perguntas diferentes: o crítico diz se o
CRM funciona; este diz se dá para usá-lo sem enxergar a tela.

## O que a primeira auditoria encontrou

Nove violações sérias nas seis rotas, e uma **crítica** que só apareceu ao auditar a paleta de
comandos **aberta** — um scanner só vê o que está na tela, e overlay fechado não está. Todas
corrigidas:

| Violação                      | Onde                                                               | Correção                                                                                     |
| ----------------------------- | ------------------------------------------------------------------ | -------------------------------------------------------------------------------------------- |
| `color-contrast` 3.90:1       | branco sobre `--brand-violet-400` (ação no tema escuro)            | token escurecido para `#7a5bc0`: 5.14:1                                                      |
| `color-contrast` 3.49:1       | `--color-text-strong` sobre a mesma cor                            | mesma correção: 4.60:1                                                                       |
| `color-contrast` 4.12:1       | `--brand-mist-500`, o texto mais apagado, sobre superfície elevada | clareado para `#888090`: 4.59:1                                                              |
| `color-contrast` 3.60:1       | `.board-kpi small` usando `--color-brand` **como texto**           | passou a `--color-brand-text`: 9.59:1                                                        |
| `color-contrast` 1.92–3.90:1  | contador da coluna do funil, branco sobre a cor da etapa           | token novo `--color-text-on-light-accent`: nenhuma cor de etapa sustenta branco              |
| `aria-progressbar-name`       | barras de probabilidade na lista e no cartão                       | a barra é o desenho do número escrito ao lado: escondida do leitor, e o número ganhou rótulo |
| `aria-prohibited-attr`        | `aria-label` num `<span>` sem papel, no cartão de indicador        | virou texto `u-sr-only`, que é de fato anunciado                                             |
| `target-size`                 | botão "mostrar senha" no login, abaixo de 24×24                    | mínimo de 24×24 (WCAG 2.2)                                                                   |
| `scrollable-region-focusable` | colunas do funil rolam e não recebiam foco                         | `tabindex="0"` e nome, para chegar às oportunidades abaixo do corte                          |

### Achados de revisão humana, no mesmo caminho

- **As colunas do funil não tinham nome.** O nome visível é um `span` dentro do cabeçalho, que
  não nomeia a `section`. Um leitor de tela encontrava seis regiões idênticas. Agora cada uma
  se chama "Etapa Discovery".
- **O nome da etapa estava em caixa alta no DOM**, pelo pipe `uppercase`. Alguns leitores
  soletram palavras totalmente maiúsculas letra por letra. A caixa alta passou para o CSS; o
  DOM guarda "Discovery".
- **`.u-sr-only` era um utilitário que não era global**: estava dentro de `owner-avatar.scss`,
  com encapsulamento de componente, e já era usado em `public-proposal.html`, onde a classe
  não existia e a legenda da tabela aparecia na tela. Foi promovido a `styles.scss`.
- **`--color-brand` era usado como cor de texto em 55 lugares.** É o token da superfície de
  ação — botão, borda, realce —, onde a WCAG cobra 3:1 e ele entrega. Como texto, o mínimo é
  4.5:1, e ele dava 3.60:1 no tema escuro. `--color-brand-text` existe para isso e dá 9.59:1.
  O nome do token não avisava, então `tokens:check` passou a avisar: usar `--color-brand` ou
  `--color-accent` em `color:` agora quebra o guarda.
- **O rótulo do login rotulava dois controles.** O `<label>` envolvia o campo _e_ o botão de
  mostrar a senha, então o botão era anunciado como se fosse o campo. Virou `label for`.
  (Corrigido junto do gate E2E.)

## Nada depende só de cor

O selo de status (`app-status-pill`) exibe glifo além da cor e anuncia a severidade por texto.
O tom do cartão de indicador, que antes vivia só no símbolo e na cor, agora tem rótulo lido.
As cores de etapa do funil são decoração: a etapa está escrita no cabeçalho da coluna e no
nome acessível da região.

## Teclado

Verificado à mão nos fluxos prioritários, com regressão automatizada onde faz sentido:

- Foco visível em tudo que recebe foco (`:focus-visible` global, com anel de 2px e halo).
- A paleta de comandos abre por `Ctrl/Cmd+K` e fecha por `Escape`.
- Overlays prendem o foco e devolvem ao gatilho ao fechar (`appOverlayHost`).
- As colunas do funil são alcançáveis e roláveis pelo teclado desde esta rodada.

## Exceções conscientes

- **Arrastar e soltar no funil não é operável por teclado.** Não é uma exceção de fato: cada
  cartão tem o botão **Mover**, que abre um diálogo e faz exatamente a mesma coisa. O arrasto é
  atalho para quem usa mouse, não o único caminho.
- **Violações `moderate`/`minor` não quebram o gate.** Entram como revisão. A alternativa —
  reprovar por qualquer apontamento — leva a desligar o gate.
- **A auditoria cobre seis rotas, não todas.** São os fluxos que a Issue prioriza. Rota nova
  entra no cenário quando passa a ser fluxo principal.

## Reduced motion

`prefers-reduced-motion` já era respeitado nas transições do Design System. As animações do
arrasto são curtas e não transportam informação: quem as desliga não perde nada além do
enfeite.
