# Tokens do Design System BeTre

Guia de uso das três camadas de tokens. Complementa
[`design-system.md`](design-system.md), que descreve os componentes.

---

## 1. As três camadas

```
src/styles/_brand.scss        1 — primitivos de marca      (ninguém consome direto)
src/styles/_semantic.scss     2 — papéis de interface      ← componentes usam esta
src/styles/_components.scss   3 — tokens de componente     ← e esta
src/styles.scss               importa as três + estilos globais
```

As camadas 2 e 3 declaram a paleta dentro de mixins por tema
(`dark-tokens` / `light-tokens`, `dark-component-tokens` / `light-component-tokens`),
aplicados por `:root[data-theme=...]`. Tokens que não dependem de tema — espaço, raio,
tipografia, movimento, camada, densidade — ficam em um `:root` único.

A separação resolve dois problemas concretos:

- **Marca muda em um lugar.** Um ajuste no roxo BeTre acontece em `_brand.scss`, e todos os
  papéis que dependem dele acompanham.
- **Tema claro não reescreve componentes.** Como os nomes semânticos descrevem papel
  (`--color-surface`, `--color-text-muted`) e não aparência (`--color-dark-bg`), o tema
  claro remapeia os mesmos nomes — os componentes não sabem qual tema está ativo.

### Camada 1 — Primitivos de marca

Valores crus. Fonte oficial do BrandBook/Plataforma BeTre:

| Valor | Papel na identidade |
| --- | --- |
| `#3C3156` | roxo profundo |
| `#675196` | roxo médio |
| `#0D0D0D` | preto |
| `#262626` | grafite |
| `#F2F2F2` | branco gelo |

Os demais degraus (`--brand-violet-400`, `--brand-mist-300`, …) são **derivados**. Eles
existem porque a paleta oficial sozinha não alcança contraste AA para texto sobre
superfície escura — ver seção 4.

**Nenhum componente referencia `--brand-*` diretamente.**

### Camada 2 — Tokens semânticos

O vocabulário que os componentes usam:

| Família | Tokens | Quando usar |
| --- | --- | --- |
| Superfície | `--color-surface`, `-muted`, `-elev`, `-elev-2`, `-hover`, `-active`, `--color-surface-translucent`, `--color-overlay` | Fundo de página, card, painel, hover, cabeçalho translúcido, backdrop |
| Texto | `--color-text-strong`, `--color-text`, `-muted`, `-faint`, `--color-text-on-accent` | Hierarquia de leitura; `on-accent` sobre cor sólida |
| Borda | `--color-border`, `--color-border-strong`, `--color-border-interactive`, `--color-divider` | Ver seção 4 sobre a diferença entre as duas últimas |
| Marca | `--color-brand`, `-strong`, `-contrast`, `-soft`, `-deep`, `-text`, `-haze` | Ação primária, realce, presença de marca |
| Foco | `--color-focus-ring`, `--color-accent-muted` | Anel de foco e seleção |
| Estado | `--color-success\|warning\|danger\|info` + `-text` + `-muted` | Traço/ícone, texto corrido e superfície do estado |
| Tipografia | `--font-display`, `--font-body`, `--font-size-*`, `--font-weight-*`, `--line-height-*` | `display` para títulos, `body` para o resto |
| Espaço | `--space-1` … `--space-12` | Escala em `rem`; não use valores fora dela |
| Raio | `--radius-sm\|md\|lg\|pill` | |
| Elevação | `--shadow-sm\|md\|cinetic` | |
| Movimento | `--motion-fast\|base\|slow`, `--motion-ease`, `--motion-ease-out` | Três durações bastam |
| Camada | `--z-base` … `--z-tooltip` | Escala fechada, ver seção 5 |
| Densidade | `--density-row-gap`, `-section-gap`, `-page-padding` | Ajustam sozinhos no breakpoint de toque |

### Camada 3 — Tokens de componente

Valores de uma família específica: controles (`--control-height-*`,
`--control-touch-target`, `--row-height`), navegação lateral (`--color-sidebar-*`),
avatares (`--avatar-*-fg`) e pílulas de status (`--status-*-fg`).

Um valor sobe para cá **quando mais de um arquivo precisa dele**. Usado em um único bloco,
continua no `.scss` do componente.

---

## 2. Temas Dark, Light e System

| `data-theme` | Comportamento |
| --- | --- |
| ausente ou `dark` | Escuro — padrão do produto |
| `light` | Claro |
| `system` | Segue `prefers-color-scheme`, e muda junto com o sistema operacional |

O atributo é aplicado em `<html>` por `public/theme-bootstrap.js`, **antes da primeira
pintura**, para não haver flash de tema incorreto. O script é um arquivo separado, e não
inline, porque a CSP de produção usa `script-src 'self'`.

Em runtime, `ThemeService` mantém `data-theme`, `color-scheme` e `meta[name=theme-color]`
coerentes, e acompanha a mudança do sistema operacional quando a preferência é `system`.

### Onde a preferência vive

Em `localStorage`, namespaced por usuário (`betre:user-preferences:<id>`), como as demais
preferências de UX. Trocar de conta no mesmo navegador troca o tema junto; no logout a
leitura volta ao namespace padrão, então o próximo boot não exibe o tema de quem saiu.

`betre:theme` é apenas o **cache de bootstrap**: antes do boot ainda não se sabe quem vai
autenticar, e o cache existe só para evitar o flash. É reescrito a cada troca de tema.

**Limitação conhecida:** a persistência é local ao dispositivo. Não existe hoje contrato de
`UserPreferences` na API; quando existir, o serviço passa a sincronizar com o backend e o
armazenamento local vira cache.

### Light não é a inversão de Dark

Alguns papéis mudam de degrau porque o contexto muda:

| Papel | Dark | Light |
| --- | --- | --- |
| Ação de marca | `--brand-violet-400` (clareado) | `--brand-violet-600` (oficial médio) |
| Realce de marca | `--brand-violet-300` | `--brand-violet-900` (oficial profundo) |
| Elevação | clarear a superfície + realce interno | aproximar do branco + sombra projetada |
| Estados | degraus claros e dessaturados | degraus escuros e saturados |
| Navegação lateral | mais profunda que a página, separa por profundidade | branca, separa por borda |

Inverter mecanicamente produziria um verde-menta ilegível sobre papel e uma barra lateral
escura pesada demais para o papel que ela tem.

## 3. Regra: nenhum hex em componente

`npm run tokens:check` falha se encontrar cor em hex em qualquer `.scss` de `src/app`.

Não é preferência estética. Cor fixa em componente é cor de **tema escuro** fixa em
componente — e o tema claro (`Leads_Web#3`) teria que caçar cada uma. Antes desta Issue
havia 34 delas espalhadas por 15 arquivos.

Precisa de uma cor que não existe? Ela vira token semântico. Se o papel é novo, o nome
descreve o papel, não a cor.

---

## 4. Escolhendo o token certo

| Situação | Token |
| --- | --- |
| Fundo da página | `--color-surface-muted` |
| Fundo de card/painel | `--color-surface` |
| Fundo de campo, item elevado | `--color-surface-elev` |
| Cabeçalho/popover que deixa o conteúdo passar por trás | `--color-surface-translucent` |
| Backdrop de modal, drawer ou wizard | `--color-overlay` |
| Título, número em destaque | `--color-text-strong` |
| Texto corrido | `--color-text` |
| Rótulo, metadado, apoio | `--color-text-muted` |
| Placeholder, texto desabilitado | `--color-text-faint` |
| Texto sobre botão primário/badge preenchido | `--color-text-on-accent` |
| Borda de campo, checkbox, seletor | `--color-border-interactive` |
| Contorno de card, divisor destacado | `--color-border-strong` |
| Divisor sutil | `--color-divider` |
| Texto de sucesso/erro em linha | `--color-success-text` / `--color-danger-text` |
| Ícone ou traço de estado | `--color-success` / `--color-danger` |
| Fundo de faixa de estado | `--color-success-muted` / `--color-danger-muted` |

---

## 5. Contraste

`npm run tokens:check` verifica **40 pares** de token contra WCAG 2.1 AA — 4.5:1 para
texto normal, 3:1 para texto grande e para limites de componente de interface (1.4.11) —
**em cada tema**. Rode antes do lint em validação local.

### Por que existem `--color-border-strong` e `--color-border-interactive`

São papéis diferentes, com exigências diferentes:

- `--color-border-interactive` é **a informação que identifica um controle** — a borda de
  um campo de texto. WCAG 1.4.11 exige 3:1, e o token atende em todas as superfícies.
- `--color-border-strong` é ênfase decorativa: contorno de card, divisor destacado. O
  componente não depende dela para ser identificado, então a exigência não se aplica.

A distinção surgiu de uma reprovação real: a borda usada nos campos ficava em 1.48:1 sobre
a superfície da página.

### Quando um par reprovar

Ajuste o **degrau derivado** em `_brand.scss`. Os cinco valores oficiais do BrandBook não
mudam para acomodar contraste — os degraus derivados existem exatamente para isso.

---

## 6. Camadas (`z-index`)

Escala fechada: `--z-base` (1), `--z-raised` (10), `--z-sticky` (20), `--z-sidebar` (40),
`--z-overlay` (50), `--z-modal` (60), `--z-toast` (70), `--z-tooltip` (80).

Um `z-index: 9999` avulso é sintoma de que a camada certa não foi escolhida, não de que a
interface precisa de mais uma.

---

## 7. Breakpoints

Escala canônica, alinhada aos valores já mais usados no código:

| Nome | Largura | Alvo |
| --- | --- | --- |
| `xs` | 480px | smartphone pequeno |
| `sm` | 640px | smartphone |
| `md` | 900px | tablet retrato |
| `lg` | 1180px | notebook |
| `xl` | 1440px | desktop |

Como `@media` não aceita custom property, o valor é literal na media query — mas **apenas
os cinco acima**. O código atual ainda tem media queries em 520px, 560px, 760px, 860px,
980px, 1100px e 1280px; a convergência para a escala acontece em `Leads_Web#6`, junto com
o shell responsivo.

A densidade responde automaticamente em `sm`: `--density-row-gap` e
`--density-page-padding` aumentam, e `--control-touch-target` (44px) fica disponível para
alvos de toque.

---

## 8. Movimento

`--motion-fast` (120ms) para micro-interação, `--motion-base` (160ms) para transição de
estado, `--motion-slow` (240ms) para entrada de overlay.

Sob `prefers-reduced-motion: reduce`, as três vão a `0ms` automaticamente — nenhum
componente precisa tratar isso individualmente.

---

## 9. Checklist de PR que toca estilo

- [ ] Nenhum hex novo em `src/app` (`npm run tokens:check`).
- [ ] Nenhuma cor de superfície ou sobreposição em `rgba()` literal: use
      `--color-surface-*`, `--color-surface-translucent` ou `--color-overlay`, que mudam
      com o tema.
- [ ] A tela foi vista nos dois temas.
- [ ] Espaçamento vem da escala `--space-*`.
- [ ] Borda de controle usa `--color-border-interactive`.
- [ ] Novo par de cor relevante entrou na lista de contraste de `tools/check-token-contrast.mjs`.
- [ ] Nenhum `z-index` fora da escala `--z-*`.
- [ ] Transição usa `--motion-*`.
