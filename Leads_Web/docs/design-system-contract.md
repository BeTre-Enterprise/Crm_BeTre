# BeTre CRM Design System 2.1 — canonical UI/UX contract

> **Applies to:** `BeTre-Enterprise/Leads_Web`  
> **Baseline audited:** `main`, 2026-08-29  
> **Purpose:** remove ambiguity for humans and AI coding agents by separating **what exists today**, **what is a reusable shared composition**, and **what is an approved product pattern**.  
> **Visual direction:** BeTre identity + Attio record-centric clarity + Linear interaction precision. External references are principles, never copy targets.
>
> **Conferido contra o codigo em 2026-08-29** (clone local de `main`): os 40 componentes do
> inventario existem nos caminhos declarados e com os seletores declarados; os 6 quality gates
> passam. Uma divergencia foi encontrada e corrigida neste arquivo — ver C2/D20, `CommandPalette`.
> Artefatos irmaos: [`design-system-manifest.json`](design-system-manifest.json) (leitura de
> maquina) e [`design-system-visual.html`](design-system-visual.html) (catalogo visual).

**Product principle:** information should lead to action. **Clareza para analisar. Velocidade para agir.**

---

# PART A — NON-NEGOTIABLE AI CONTRACT

## A1. Read order before writing UI code

An AI coding agent MUST resolve a UI task in this order:

1. Read the feature/domain behavior and API contract being changed.
2. Search the repository for an existing shared primitive or existing feature wrapper.
3. Read `docs/design-system-catalog.md` for current reusable component APIs.
4. Read `docs/design-system.md` for behavior decisions and overlay/list/form rules.
5. Read `docs/design-tokens.md`, `_semantic.scss` and `_components.scss` for token use.
6. Use this file for target composition, visual hierarchy and cross-screen consistency.
7. Only then use external product references such as Attio/Linear to resolve a pattern not already specified.

**Never reverse this order.** A screenshot or inspiration reference does not override source code, business behavior, permissions, accessibility or API contracts.

## A2. Status vocabulary used by this document

| Marker                   | Meaning                                                                 | What the AI may do                                                     |
| ------------------------ | ----------------------------------------------------------------------- | ---------------------------------------------------------------------- |
| **EXISTING · SHARED**    | Confirmed reusable primitive under `src/app/shared/ui`                  | Import and reuse it. Do not recreate locally.                          |
| **EXISTING · COMPOSITE** | Confirmed reusable shared product composition outside `shared/ui`       | Reuse it when the domain matches.                                      |
| **EXISTING · DOMAIN**    | Domain-specific wrapper/component already present in a feature          | Search the feature and reuse; do not assume it belongs in `shared/ui`. |
| **APPROVED · PATTERN**   | Canonical UX composition for the CRM, built from existing primitives    | Compose existing pieces; a new primitive requires justification.       |
| **PROPOSED**             | Desired future reusable capability not confirmed in the current catalog | Do not import by guessed name. Create only through deliberate DS work. |
| **REFERENCE ONLY**       | External inspiration                                                    | Never copy implementation or pixels literally.                         |

## A3. Conflict resolution

- If this document names an **existing component API** differently from source, **source + current component catalog win** and this file must be corrected.
- If source is visually inconsistent but behavior is correct, preserve behavior and migrate styling incrementally.
- If an approved pattern requires a component that is not confirmed as shared, first search the repository. If none exists, decide whether it belongs in shared DS or remains a feature composition.
- Never create a duplicate because the visual catalog contains a static HTML imitation. The HTML is documentation, not implementation source.

## A4. Hard prohibitions

- No new hex colors inside feature/component SCSS; use semantic/component tokens.
- No arbitrary z-index outside the closed `--z-*` scale.
- No local `.form-alert` or field wrapper that duplicates shared form primitives.
- No raw domain status → color mapping in page templates; domain wrappers own translation.
- No error + empty state at the same time.
- No full CRUD form inside a modal when it needs its own URL, reload, deep link or long scroll.
- No color-only status, hover-only discoverability or icon-only action without accessible name.
- No fake KPI/chart/business data in production implementation.
- No automatic change from current Dark default to Light. Theme-default change requires an explicit product issue.
- No placeholder-letter logo or hand-redrawn BeTre symbol when the official branding asset/component exists.
- No feature-local pseudo-dropdown that visually imitates a shared primitive without full keyboard/a11y behavior.

---

# PART B — FOUNDATIONS

## B1. Product character

The CRM is a daily-use B2B commercial workspace covering leads, companies, contacts, opportunities, activities, estimates, proposals, administration, audit/LGPD, notifications and guidance. It must feel **precise, intelligent, calm under density, commercial, modern, action-oriented and trustworthy**.

Avoid “generic AI dashboard” styling: decorative glow, glassmorphism, neon, giant empty hero blocks, excessive cards, gradients as default surfaces and decorative charts.

## B2. Design DNA

### Attio — record-centric clarity · REFERENCE ONLY

- Records and relationships are the center of work.
- List, board, timeline and record detail are different views of connected commercial data.
- Attributes, owners, status, relationships and next actions remain visible without turning the UI into card soup.

### Linear — interaction precision · REFERENCE ONLY

- Keyboard-friendly navigation, contextual actions, fast selection and short transitions.
- Dense information should remain calm through alignment, hierarchy and disclosure.

### BeTre — identity · AUTHORITATIVE

- Official mark geometry, gradients and graphic motifs come from the supplied Figma source described below.
- Violet identifies brand/action/selection; it does not flood every surface.
- Hanken Grotesk is the current product display/title token; Inter is body/UI in the audited CRM code.
- Dark, Light and System are supported. **Dark is the current default product behavior.**

## B2.1. Official Figma brand source — AUTHORITATIVE VISUAL INPUT

Brand-specific geometry and graphic language must be checked against the official Figma file **“BeTre — Artes Oficiais (finalizados)”** before an AI redraws or substitutes a mark.

Audited structure of the supplied file:

| Figma source            | Node         | What it establishes                                                                 |
| ----------------------- | ------------ | ----------------------------------------------------------------------------------- |
| Page `COVER`            | `3003:11586` | Only top-level page found in this file                                              |
| `Thumbnail`             | `3006:8563`  | Black canvas, ice-white BeTre symbol, Inter presentation style                      |
| Official symbol group   | `3006:11224` | Exact BeTre mark geometry; do not replace with a letter or hand-drawn approximation |
| `Gradientes`            | `3146:17`    | `#675196 → #0D0D0D`, `#675196 → #3C3156`, `#262626 → #0D0D0D`                       |
| `Grafismos – Gradiente` | `3147:21`    | Gradient-based BeTre graphic motifs                                                 |
| `Grafismos – Flat`      | `3147:106`   | Flat outline motifs using `#675196`                                                 |

### Brand implementation rules

1. **Never use a placeholder “B” as the BeTre logo** in product documentation, shells or examples when the official asset/component is available.
2. Reuse `app-betre-logo` / branding assets in the application. Do not author a new SVG from memory.
3. The visual catalog may embed the exact exported geometry to document the brand; production code should still use the project’s canonical branding asset path/component.
4. Official gradients and graphic motifs are **brand-presence tools**, not automatic backgrounds for tables, forms or every card.
5. The Figma file inspected here does **not** expose a broader multi-page brand manual. Do not invent additional Figma-derived rules that are not visible in this source.
6. Product typography/tokens continue to follow the audited CRM code unless a separate official brand source explicitly overrides them.

## B3. Three token layers — existing architecture

```text
src/styles/_brand.scss        -> raw BeTre primitives; components never consume directly
src/styles/_semantic.scss     -> interface roles; components consume these
src/styles/_components.scss   -> family-specific tokens; components consume these
src/styles.scss               -> global composition
```

### Official BeTre primitives already represented in code

| Primitive     |     Value |
| ------------- | --------: |
| Deep violet   | `#3C3156` |
| Medium violet | `#675196` |
| Black         | `#0D0D0D` |
| Graphite      | `#262626` |
| Ice white     | `#F2F2F2` |

Derived violet, neutral and semantic ramps exist for WCAG contrast. **Do not bypass them with local hex values.**

## B4. Semantic visual roles

| Role               | Light     | Dark      |
| ------------------ | --------- | --------- |
| Page/surface muted | `#F2F2F2` | `#0D0D0D` |
| Surface            | `#FFFFFF` | `#141318` |
| Elevated surface   | `#FBFAFC` | `#1B1920` |
| Elevated 2         | `#F4F2F7` | `#232028` |
| Text strong        | `#1A1622` | `#F4F1F8` |
| Text               | `#3A3446` | `#C8C2D0` |
| Text muted         | `#5C5570` | `#A59DAF` |
| Text faint         | `#6F6885` | `#888090` |
| Border             | `#E2DFE8` | `#26232C` |
| Interactive border | `#8B8299` | `#70697C` |
| Brand action       | `#675196` | `#7A5BC0` |
| Brand strong       | `#3C3156` | `#A890E3` |

## B5. Typography

```css
--font-display: 'Hanken Grotesk', 'Helvetica Neue', Inter, ui-sans-serif, system-ui, ...;
--font-body: Inter, 'Helvetica Neue', ui-sans-serif, system-ui, ...;
```

| Token             | Size | Typical use                             |
| ----------------- | ---: | --------------------------------------- |
| `--font-size-xs`  | 12px | caption, compact metadata               |
| `--font-size-sm`  | 13px | dense tables, secondary UI              |
| `--font-size-md`  | 14px | default body/control                    |
| `--font-size-lg`  | 16px | high-emphasis body/section copy         |
| `--font-size-xl`  | 20px | section heading                         |
| `--font-size-2xl` | 24px | page title / compact dashboard emphasis |

Weights: 400 regular, 500 medium, 600 semibold. Avoid bold-heavy product screens. Use tabular numerals for KPI/money columns when available.

## B6. Spacing, radius, control and density tokens

Base spacing is a 4px-derived scale: `--space-1` 4px, `2` 8px, `3` 12px, `4` 16px, `5` 20px, `6` 24px, `7` 28px, `8` 32px, `10` 40px, `12` 48px.

| Token                    | Value |
| ------------------------ | ----: |
| `--radius-sm`            |   6px |
| `--radius-md`            |   8px |
| `--radius-lg`            |  12px |
| `--radius-pill`          | 999px |
| `--control-height-sm`    |  28px |
| `--control-height-md`    |  32px |
| `--control-height-lg`    |  40px |
| `--control-touch-target` |  44px |
| `--row-height`           |  36px |

The product is compact by default. Touch breakpoints loosen density without shrinking readability or interaction targets.

## B7. Breakpoints, motion and z-index

| Breakpoint |  Width |
| ---------- | -----: |
| `xs`       |  480px |
| `sm`       |  640px |
| `md`       |  900px |
| `lg`       | 1180px |
| `xl`       | 1440px |

Motion: 120ms micro, 160ms state, 240ms overlay. `prefers-reduced-motion` reduces all three to 0ms.

Closed z-index scale: base 1, raised 10, sticky 20, sidebar 40, overlay 50, modal 60, toast 70, tooltip 80.

---

# PART C — AUTHORITATIVE EXISTING COMPONENT INVENTORY

This part answers **what exists now**. Every component shown in the visual HTML uses the same status marker. A static visual sample does not create a new Angular API.

## C1. Inventory matrix

| Component / contract              | Selector or use                       | Status                  | Source                                                                   |
| --------------------------------- | ------------------------------------- | ----------------------- | ------------------------------------------------------------------------ |
| **Buttons**                       | `.ui-button` classes                  | EXISTING · GLOBAL STYLE | `src/styles.scss`                                                        |
| **ActionButton**                  | `app-action-button`                   | EXISTING · SHARED       | `src/app/shared/ui/action-button`                                        |
| **BeTreLogo**                     | `app-betre-logo`                      | EXISTING · SHARED       | `src/app/shared/ui/betre-logo`                                           |
| **Breadcrumbs**                   | `app-breadcrumbs`                     | EXISTING · SHARED       | `src/app/shared/ui/breadcrumbs`                                          |
| **PageHeader**                    | `app-page-header`                     | EXISTING · SHARED       | `src/app/shared/ui/page-header`                                          |
| **EntityTabs**                    | `app-entity-tabs`                     | EXISTING · SHARED       | `src/app/shared/ui/entity-tabs`                                          |
| **DataTableShell**                | `app-data-table-shell`                | EXISTING · SHARED       | `src/app/shared/ui/data-table-shell`                                     |
| **SortableHeader**                | `th[app-sortable-header]`             | EXISTING · SHARED       | `src/app/shared/ui/data-table-shell`                                     |
| **FilterBar**                     | `app-filter-bar`                      | EXISTING · SHARED       | `src/app/shared/ui/filter-bar`                                           |
| **FormField**                     | `app-form-field`                      | EXISTING · SHARED       | `src/app/shared/ui/forms/form-field`                                     |
| **TextField**                     | `app-text-field`                      | EXISTING · SHARED       | `src/app/shared/ui/forms/text-field`                                     |
| **TextareaField**                 | `app-textarea-field`                  | EXISTING · SHARED       | `src/app/shared/ui/forms/textarea-field`                                 |
| **SelectField**                   | `app-select-field`                    | EXISTING · SHARED       | `src/app/shared/ui/forms/select-field`                                   |
| **CheckboxField**                 | `app-checkbox-field`                  | EXISTING · SHARED       | `src/app/shared/ui/forms/checkbox-field`                                 |
| **MoneyInput**                    | `app-money-input`                     | EXISTING · SHARED       | `src/app/shared/ui/money-input`                                          |
| **CurrencySelect**                | `app-currency-select`                 | EXISTING · SHARED       | `src/app/shared/ui/currency-select`                                      |
| **OwnerSelect**                   | `app-owner-select`                    | EXISTING · SHARED       | `src/app/shared/ui/owner-select`                                         |
| **RichTextEditor**                | `app-rich-text-editor`                | EXISTING · SHARED       | `src/app/shared/ui/rich-text-editor`                                     |
| **FormErrorSummary**              | `app-form-error-summary`              | EXISTING · SHARED       | `src/app/shared/ui/form-error-summary`                                   |
| **InlineMessage**                 | `app-inline-message`                  | EXISTING · SHARED       | `src/app/shared/ui/feedback/inline-message`                              |
| **Skeleton**                      | `app-skeleton`                        | EXISTING · SHARED       | `src/app/shared/ui/feedback/skeleton`                                    |
| **EmptyState**                    | `app-empty-state`                     | EXISTING · SHARED       | `src/app/shared/ui/states`                                               |
| **ErrorState**                    | `app-error-state`                     | EXISTING · SHARED       | `src/app/shared/ui/states`                                               |
| **LoadingState**                  | `app-loading-state`                   | EXISTING · SHARED       | `src/app/shared/ui/states`                                               |
| **StatusPill**                    | `app-status-pill`                     | EXISTING · SHARED       | `src/app/shared/ui/status-pill`                                          |
| **ConfirmDialog**                 | `app-confirm-dialog`                  | EXISTING · SHARED       | `src/app/shared/ui/dialogs`                                              |
| **OverlayHost**                   | `[appOverlayHost]`                    | EXISTING · SHARED       | `src/app/shared/ui/overlay`                                              |
| **ToastViewport / ToastService**  | `app-toast-viewport`                  | EXISTING · SHARED       | `src/app/shared/ui/toast`                                                |
| **GlobalLoading**                 | `app-global-loading`                  | EXISTING · SHARED       | `src/app/shared/ui/global-loading`                                       |
| **ConcurrencyConflictPrompt**     | `app-concurrency-conflict-prompt`     | EXISTING · SHARED       | `src/app/shared/ui/concurrency-conflict`                                 |
| **EntityAvatar**                  | `app-entity-avatar`                   | EXISTING · SHARED       | `src/app/shared/ui/entity-avatar`                                        |
| **OwnerAvatar**                   | `app-owner-avatar`                    | EXISTING · SHARED       | `src/app/shared/ui/owner-avatar`                                         |
| **MoneyValue**                    | `app-money-value`                     | EXISTING · SHARED       | `src/app/shared/ui/value`                                                |
| **DateTimeValue**                 | `app-date-time-value`                 | EXISTING · SHARED       | `src/app/shared/ui/value`                                                |
| **RichContent**                   | `app-rich-content`                    | EXISTING · SHARED       | `src/app/shared/ui/rich-content`                                         |
| **Header**                        | `app-header`                          | EXISTING · SHELL        | `src/app/shared/ui/header`                                               |
| **Sidebar**                       | `app-sidebar`                         | EXISTING · SHELL        | `src/app/shared/ui/sidebar`                                              |
| **TutorialHub**                   | `app-tutorial-hub`                    | EXISTING · SHELL        | `src/app/shared/ui/tutorial-hub`                                         |
| **CommunicationPreferencesPanel** | `app-communication-preferences-panel` | EXISTING · COMPOSITE    | `src/app/shared/relationship/components/communication-preferences-panel` |
| **ImportantDatesPanel**           | `app-important-dates-panel`           | EXISTING · COMPOSITE    | `src/app/shared/relationship/components/important-dates-panel`           |

## C2. Things the AI MUST NOT assume exist as reusable shared primitives

The current shared catalog does **not** confirm reusable primitives with these names/contracts:

- `Button Angular component`
- `RadioField`
- `SwitchField`
- `MultiSelect`
- `Combobox`
- `DatePicker`
- `DateTimePicker component`
- `Generic Drawer component`
- `Generic Sheet component`
- `Generic Popover component`
- `Generic Tooltip component`
- `Generic CommandPalette component` — **atencao:** nao existe um primitive _generico_ em
  `shared/ui`, mas **existe uma implementacao de dominio** em
  `src/app/features/global-search/components/command-palette` (EXISTING · DOMAIN), com spec
  propria e montada pelo `app-header`. Reuse-a; nao escreva outra.

If a task needs one, search the repository first. If no reusable implementation exists, create it only through deliberate design-system work; do not invent an import path from this document.

## C3. Actions

### `.ui-button` · EXISTING · GLOBAL STYLE

There is no requirement to wrap every button in an Angular component. Page/form actions use native `<button>`/`<a>` with global classes.

```html
<button class="ui-button ui-button--primary">Salvar</button>
<button class="ui-button ui-button--secondary">Cancelar</button>
<button class="ui-button ui-button--ghost">Mais ações</button>
<button class="ui-button ui-button--danger">Desativar</button>
```

Rules: one dominant primary action per region; danger only for destructive intent; disabled state must remain legible; icon-only controls need an accessible label/tooltip where meaning is not universal.

### `app-action-button` · EXISTING · SHARED

Use inside a row/card where the accessible name must identify the target record. Inputs documented by the current catalog: `link`, `ariaLabel`, `label`, `tone`, `variant`, `type`, `disabled`; output `pressed`. Do not replace normal header/form buttons with this component just for consistency theater.

## C4. Page structure and navigation

### `app-page-header` · EXISTING · SHARED

Inputs: `title` (required), `eyebrow`, `description`; projected `[actions]`. The title is the page `<h1>`; do not add a second `<h1>`.

### `app-breadcrumbs` · EXISTING · SHARED

Route-derived breadcrumb trail. Use on nested/detail workflows, not top-level pages that gain no information from it.

### `app-entity-tabs` · EXISTING · SHARED

Inputs: `tabs: readonly EntityTabItem[]`, `active`, `ariaLabel`; output `activeChange`. It owns `tablist`, `aria-selected`, roving keyboard order and Arrow/Home/End behavior. Do not rebuild tab semantics in Company/Contact/Opportunity features.

### `app-header`, `app-sidebar`, `app-tutorial-hub` · EXISTING · SHELL

- `app-header` belongs to `AppLayout` and emits `menuToggle`.
- `app-sidebar` belongs to `AppLayout`, receives `collapsed`, emits `collapseToggle`.
- `app-tutorial-hub` is mounted by the shell; features should not instantiate duplicate tutorial systems.

## C5. Form primitives — all states are part of the contract

### `app-form-field` · EXISTING · SHARED

Inputs: `label`, `controlId`, `hint`, `error`, `required`, `hideLabel`. Use directly only when a custom control does not already have a dedicated shared field wrapper.

### Shared CVA behavior

- Error appears after interaction (`touched`/`dirty`), not on untouched required fields.
- API/cross-field `error` overrides local validator text.
- `aria-invalid`, `aria-required`, `aria-describedby` and `role="alert"` are managed by the primitive.
- Feedback line reserves height to prevent layout jumping.
- Disabled state comes from the Angular control rather than ad-hoc template flags where the CVA contract applies.

### `app-text-field` · EXISTING · SHARED

Supported `type`: `text`, `email`, `url`, `tel`, `search`, `password`, `number`, `date`, `datetime-local`. Specific inputs include `inputMode`, `maxLength`, `step`; common field inputs include label/hint/error/placeholder/readOnly/autocomplete.

Required visual documentation states: default, populated, focus, hint, required, validation error, server error, disabled, read-only, search, password, number/date variants.

### `app-textarea-field` · EXISTING · SHARED

Specific inputs: `rows` (default 4), `maxLength`. Same validation/ARIA contract as TextField. Long free text should not be replaced with RichTextEditor unless formatting is business-relevant.

### `app-select-field` · EXISTING · SHARED

Inputs include `options: readonly SelectOption[]`, `emptyLabel`, `preserveUnknownValue` (default true), `unknownValueLabel`. Preserve unknown values so an archived/inactive option is not silently erased when editing old records.

### SelectField open state and dropdown policy — IMPORTANT

`app-select-field` currently renders a native HTML `<select>`. Therefore:

- the **closed control** can and must follow CRM tokens, border, radius, focus, error and disabled states;
- the browser/operating-system **open option popup is not fully styleable cross-browser**;
- the visual HTML documents a canonical open-menu target so designers/agents know the intended appearance, but it is **not evidence that a shared Listbox/Combobox component exists**.

#### Canonical open dropdown visual anatomy — APPROVED · PATTERN

When a deliberate feature/DS issue requires a custom dropdown/listbox/combobox, use this visual contract:

| Part                 | Contract                                                                                               |
| -------------------- | ------------------------------------------------------------------------------------------------------ |
| Trigger              | Same control vocabulary as form fields; minimum 36px visual height, 44px touch target where applicable |
| Trigger → menu gap   | 6px                                                                                                    |
| Menu surface         | `--color-surface`, strong border, `--shadow-md`, ~10px radius                                          |
| Menu width           | At least trigger width; do not create a narrow detached option column                                  |
| Menu max height      | ~286px then internal scrolling                                                                         |
| Option               | ~34–36px default; clear horizontal padding and text alignment                                          |
| Hover/focused option | `--color-surface-hover` + visible text; not color-only                                                 |
| Selected option      | Brand haze + label + check/semantic indicator; never color alone                                       |
| Disabled option      | Faint text + `aria-disabled`; remains identifiable                                                     |
| Group label          | Small, muted semantic label; use separators sparingly                                                  |
| Search               | Use for long/dynamic lists such as owners; remains inside menu and does not create page scroll         |
| Placement            | Below by default; flip above on viewport collision                                                     |

#### Interaction/a11y contract for a custom selector

A custom selector must implement the complete pattern, not only the styling:

- `role="combobox"`/`listbox` semantics appropriate to the implementation;
- `aria-expanded`, active/selected state and accessible label;
- Arrow Up/Down navigation;
- Home/End when useful;
- Enter/Space selection;
- Escape closes without surprise and returns focus deterministically;
- typeahead or search for long lists;
- touch behavior and viewport collision handling;
- selected, hovered, focused, disabled, loading, empty/no-results and error states.

**AI prohibition:** never build an absolutely-positioned feature-local pseudo-dropdown just to match the visual catalog. If exact popup styling is a product requirement, create/reuse one accessible shared listbox/combobox/popover foundation, test it, and then migrate selectors deliberately.

`CurrencySelect` and `OwnerSelect` inherit the same rule. Their shared business vocabulary already exists; a future visual-popup migration must not duplicate those domain contracts.

### `app-checkbox-field` · EXISTING · SHARED

Use for independent boolean choice. Do not style a checkbox as a switch unless a real switch primitive is deliberately added to the DS.

### `app-money-input` · EXISTING · SHARED

Inputs documented by the catalog: `currency` (BRL default), `sign`, `minimum`, `ariaLabel`. Keep monetary display/entry semantics consistent with `MoneyValue` and domain currency rules.

### `app-currency-select` · EXISTING · SHARED

Use for shared currency vocabulary. Do not create a feature-local currency select.

### `app-owner-select` · EXISTING · SHARED

Inputs include `id`, `label`, `emptyLabel`, `includeEmpty`, `hint`. Reuse for CRM ownership rather than feature-local user selects where the meaning is owner.

### `app-rich-text-editor` + `app-rich-content` · EXISTING · SHARED

Editor accepts `id` and `placeholder`; rendered content goes through `app-rich-content`, which sanitizes. Do not render proposal HTML through raw `innerHTML` in feature code.

### `app-form-error-summary` · EXISTING · SHARED

Inputs: `title`, `errors`. Use for form/cross-field problems that do not belong to one field. Field errors remain on their fields.

## C6. Feedback and async state

### Severity vocabulary

Exactly: `neutral`, `info`, `success`, `warning`, `danger`. Do not create a sixth severity inside a feature.

### `app-inline-message` · EXISTING · SHARED

Inputs: `severity`, `title`, `message`. Use when the information belongs to a region and the user needs it while deciding. Warning/danger announce urgently; info/success use status semantics. Color is never the only signal.

### `app-skeleton` · EXISTING · SHARED

Inputs: `width` (default 100%), `height` (default 1rem). Use only when the final shape is predictable.

### `app-empty-state`, `app-error-state`, `app-loading-state` · EXISTING · SHARED

- `EmptyState`: region genuinely has no records/content and can present an action.
- `ErrorState`: blocking regional load failure.
- `LoadingState`: shape is unknown; otherwise prefer Skeleton.
- A filtered-empty list is **not** the same state as a database-empty list; `DataTableShell` handles the distinction.

### `app-toast-viewport` + `ToastService` · EXISTING · SHARED SINGLETON

Use for transient confirmation after something already happened. Never use toast as the only location for a field validation problem or a persistent decision warning.

### `app-global-loading` · EXISTING · SHARED SINGLETON

Only for app-wide blocking waits. Do not replace local skeleton/loading states with a global bar.

### `app-concurrency-conflict-prompt` · EXISTING · SHARED SINGLETON

Use through its service contract when concurrent edits conflict. Do not invent separate conflict dialogs per feature.

## C7. Status, identity and canonical value display

### `app-status-pill` · EXISTING · SHARED PRESENTATION PRIMITIVE

Inputs: `label`, `tone`. **Feature screens should not use it directly for business status mapping.** Domain wrappers translate domain state → label/tone and delegate presentation to StatusPill.

### `app-entity-avatar` · EXISTING · SHARED

Inputs: `initials`, `label`, `tone`, `size`. Entity type tokens currently distinguish company, contact, lead, opportunity, user and danger.

### `app-owner-avatar` · EXISTING · SHARED

Inputs: `ownerId`, `label`, `initials`, `email`, `roles`, `emptyLabel`, `floatingTooltip`. Use for ownership identity; do not manually derive inconsistent owner badges.

### `app-money-value` · EXISTING · SHARED

Inputs: `value`, `currency` (BRL default), `sign`. Money formatting should not be reimplemented in page templates.

### `app-date-time-value` · EXISTING · SHARED

Input: `value`. Date/time formatting belongs in one canonical presentation path rather than hand-written pipes/strings per screen.

## C8. Lists and data surfaces

### `app-data-table-shell` · EXISTING · SHARED

Inputs include: `loading`, `empty`, `filtered`, `errorMessage`, empty/no-results copy, `totalItems`, `page`, `pageSize`, `sortBy`, `sortDir`, `skeletonRows`. Outputs: `pageChange`, `sortChange`. Slots: `[filters]`, `[table]`, `[empty-actions]`, `[no-results-actions]`.

Required behavior: region-labelled scroll container, nav-labelled pagination, skeleton loading, separate no-record/no-result states and responsive cards under 640px when cells provide `data-label`.

### `th[app-sortable-header]` · EXISTING · SHARED

Inputs: `column`, `sortBy`, `sortDir`; output `sortChange`. `aria-sort` belongs on `<th>`; direction is shown by arrow, not color alone. New column sort starts ascending.

### `app-filter-bar` · EXISTING · SHARED

Inputs: `hasAdvanced`, `advancedLabel`, `activeAdvancedCount`; outputs `submitted`, `cleared`. Advanced region opens automatically when hidden advanced filters are active.

## C9. Overlays and destructive actions

### `[appOverlayHost]` · EXISTING · SHARED DIRECTIVE

Inputs aliases: `appOverlayHostInitialFocus`, `appOverlayHostActive`; output `dismissed`. Owns focus entry, focus trap, focus restoration and Escape. `role="dialog"`/`aria-modal` belong to the panel, not the scrim.

### `app-confirm-dialog` · EXISTING · SHARED

Inputs: `open`, `title`, `message`, `confirmText`, `cancelText`, `tone`, `impact`, `requireReason`, `reasonLabel`, `reasonHint`. Outputs: `confirmed` (reason string when applicable), `cancelled`. Destructive confirmations should describe impact instead of generic “Tem certeza?”.

### Modal vs drawer vs page decision

| Need                                                  | Pattern                                                                                  |
| ----------------------------------------------------- | ---------------------------------------------------------------------------------------- |
| Blocking decision, few fields                         | Modal / ConfirmDialog                                                                    |
| Contextual side information without losing background | Drawer pattern using OverlayHost; do not assume a generic shared Drawer component exists |
| Many fields, URL/reload/share/long work               | Page                                                                                     |

## C10. Existing shared relationship compositions

### `app-communication-preferences-panel` · EXISTING · COMPOSITE

Source: `src/app/shared/relationship/components/communication-preferences-panel`. Required input: `contactId`. It composes `ConfirmDialog`, `TextField`, `ErrorState`, `LoadingState`, ToastService, permissions and backend decisions. It intentionally treats silence as **not permission** and does not reimplement send-eligibility rules in the frontend.

### `app-important-dates-panel` · EXISTING · COMPOSITE

Source: `src/app/shared/relationship/components/important-dates-panel`. Required inputs: `owner` (`Contact | Company`) and `ownerId`. It composes SelectField, TextField, Empty/Error/Loading states and permission-aware actions. Year is intentionally optional; inactive dates remain inspectable.

---

# PART D — APPROVED PRODUCT COMPOSITIONS

These are **not automatically shared Angular components**. They are canonical ways to compose existing primitives for CRM workflows.

## D1. App shell

**APPROVED · PATTERN.** Single scrollable main region inside AppLayout; sidebar becomes drawer near 920px; pages do not create competing document scroll regions.

## D2. Record list

**APPROVED · PATTERN.** PageHeader + FilterBar + DataTableShell + domain status wrappers + owner/value primitives. Toolbar order: search → primary filters → advanced filters → view/display controls → primary create action.

## D3. Saved/commercial views

**APPROVED · PATTERN.** Represent different filter/sort/column/grouping configurations without duplicating the underlying records. If saved-view persistence is not implemented, do not fake persistence in local UI.

## D4. Selection + bulk action bar

**APPROVED · PATTERN.** Selection changes the toolbar context. Show count, allowed actions and clear selection. Destructive bulk actions require confirmation and permission checks.

## D5. Company 360

**APPROVED · PATTERN.** Record header + EntityTabs + main relationship/work history + contextual side facts/actions. Avoid a generated CRUD detail page made of equal cards.

## D6. Contact 360

**APPROVED · PATTERN.** Identity/contact channels + company relationship + activities/timeline + important dates + communication preferences, composing the existing shared relationship panels where applicable.

## D7. Lead workspace

**APPROVED · PATTERN.** Qualification should reveal next action, ownership, source/status and conversion path. A wizard may be overlay only while it remains short and resumability is unnecessary.

## D8. Opportunity 360

**APPROVED · PATTERN.** Value/currency, stage, owner, company/contact relationships, next activity, estimates/proposals and timeline visible through one record workspace.

## D9. Pipeline / Kanban

**APPROVED · PATTERN.** Columns represent real opportunity stages. Card shows account/opportunity identity, value, owner, next action and age/attention only when meaningful. Drag/drop must not bypass domain validation.

## D10. Activities / Agenda

**APPROVED · PATTERN.** Prioritize due/overdue, subject, related record, owner and next action. Calendar/list/week are representations of the same activity domain, not separate truth.

## D11. Dashboard

**APPROVED · PATTERN.** 3–5 meaningful KPIs followed by actionable lists/charts. Charts answer a question and use real data; avoid KPI-card walls.

## D12. Minha operação

**APPROVED · PATTERN.** Action-first personal workspace: overdue activities, today, leads needing action, proposals/opportunities requiring follow-up. It is not a duplicate executive dashboard.

## D13. Estimates

**APPROVED · PATTERN.** Structured pricing/composition with canonical MoneyInput/MoneyValue/CurrencySelect. Totals and validation remain obvious; complex editors use page/workspace rather than giant modal.

## D14. Proposal editor

**APPROVED · PATTERN.** RichTextEditor + structured commercial items + proposal status + send/preview actions. Public proposal route remains outside authenticated CRM chrome.

## D15. Timeline

**APPROVED · PATTERN.** Chronological record history with actor, action/event, timestamp, contextual text and optional details. Use DateTimeValue where applicable.

## D16. Admin / permissions

**APPROVED · PATTERN.** Searchable semantic permission groups, clear scope, sticky save when long, no giant undifferentiated checkbox wall.

## D17. Audit / LGPD

**APPROVED · PATTERN.** Filterable actor/action/resource/time history; sensitive actions show consequence and authorization. Privacy/destructive flows use clear confirmation impact and reason when required.

## D18. Notifications

**APPROVED · PATTERN.** Unread state must use more than color. Opening/marking read is distinct from navigating to related record.

## D19. Empty/loading/error

**APPROVED · PATTERN.** State priority: forbidden → blocking error → initial loading → content → empty/filtered-empty. Background refresh preserves existing content.

## D20. Global search / command palette

**APPROVED · PATTERN, NOT CONFIRMED AS A GENERIC `shared/ui` primitive.** The CRM may use existing global search/quick-create behavior, but an AI must search current source before importing or creating `CommandPalette`.

**Estado verificado no codigo (2026-08-29):** o palette ja existe como componente de dominio em
`src/app/features/global-search/components/command-palette` (`app-command-palette`), consumido pelo
`app-header` e coberto por `command-palette.spec.ts`. Ele consome `GlobalSearchService` e o endpoint
`GET /api/v1/search`. Qualquer trabalho de busca global parte dele. If implemented/reworked, use keyboard-accessible search, grouped results/actions, visible shortcuts and Escape semantics.

---

# PART E — VISUAL AND INTERACTION RULES

## E1. Card/surface rule

Cards group real related information. Do not wrap every section in a bordered rounded rectangle. Prefer flat page sections, dividers and tables; use elevation mainly for overlays/popovers/sticky floating UI.

## E2. Data density

Default table row target aligns with the existing compact system (`--row-height: 36px`) while mobile/touch affords 44px targets. Do not imitate marketing whitespace inside operational lists.

## E3. Status and color

Status combines text + tone + optional icon. Domain mapping is centralized. Violet is brand/action/selection, not generic positive state. Green means success/allowed; amber warning; red danger/negative; blue info.

## E4. Focus

Focus is always visible and must meet component-boundary contrast. Never remove native focus without an equal or better token-driven replacement.

## E5. Microcopy

- Direct, professional Brazilian Portuguese.
- Action labels say what happens: `Marcar como perdida`, not `OK`.
- Errors tell the user what to do when possible.
- Filtered-empty copy suggests changing filters, not creating duplicate records.
- No “Ops”, emoji or internal backend jargon in product copy.

## E6. Responsive

- 320px minimum application support.
- Sidebar becomes drawer around 920px.
- DataTableShell supports card transformation under 640px with `data-label`.
- No page-level horizontal overflow; a genuinely wide local table may own its own scroll container.
- Mobile sheets/overlays scroll internally and keep footer actions reachable.

## E7. Accessibility

- WCAG 2.1 AA baseline.
- Correct heading hierarchy and landmarks.
- Keyboard support for tabs, tables/headers, overlays and actions.
- Focus trap/restoration for overlays.
- Semantic table headers and `aria-sort`.
- Color never the only state signal.
- Reduced motion respected through tokens.
- Error association and live-region priority remain meaningful.

---

# PART F — IMPLEMENTATION GOVERNANCE

## F1. Existing quality gates

- `tokens:check`
- `layers:check`
- `ds:check`
- `ds:duplication`
- `lint`
- `typecheck`
- `Playwright/Axe where applicable`

`ds:check` keeps the shared catalog synchronized with `shared/ui`. `ds:duplication` prevents known duplicated field/form patterns from growing. `tokens:check` prevents component hex and validates contrast pairs. `layers:check` prevents arbitrary fixed z-index.

## F2. Component creation decision tree

```text
Need UI behavior
  ↓
Does shared/ui already provide it? ── yes → reuse
  │ no
  ↓
Does shared/ or feature domain already provide a reusable composition? ── yes → reuse
  │ no
  ↓
Is the behavior generic across 2+ near-term modules? ── yes → propose shared DS primitive
  │ no
  ↓
Keep it as a feature composition using shared primitives
```

## F3. Migration order

1. Preserve tokens and current theme support.
2. Eliminate local duplicates in touched files.
3. Stabilize shared primitives and states.
4. Standardize shell and page structure.
5. Standardize list/filter/table patterns.
6. Standardize record 360 compositions.
7. Standardize pipeline/activities/proposals/admin.
8. Validate dark/light, responsive, keyboard and Axe.
9. Add strategic visual-regression coverage.

## F4. Visual regression targets

- App shell in Dark and Light.
- TextField/SelectField error + disabled states.
- DataTableShell normal/loading/empty/filtered-empty/mobile-card states.
- ConfirmDialog with impact/reason.
- Company/Contact/Opportunity 360 representative composition.
- Pipeline board at laptop and narrow width.
- Proposal editor/public proposal.
- Permissions/Audit high-density screens.

## F5. Definition of Done for any UI issue

- [ ] Existing component searched before new component creation
- [ ] Correct status marker from this document respected
- [ ] Semantic/component tokens only
- [ ] Dark + Light checked
- [ ] 320px/narrow state usable
- [ ] No document-level horizontal overflow
- [ ] Loading state
- [ ] Empty and filtered-empty differentiated where applicable
- [ ] Blocking error state
- [ ] Field/server error behavior correct
- [ ] Keyboard interaction works
- [ ] Visible focus
- [ ] Overlay focus trap/restore/Escape correct
- [ ] Reduced motion respected
- [ ] No domain status color mapping duplicated
- [ ] Permissions/business rules preserved
- [ ] No fake business data
- [ ] Lint/typecheck/tests pass
- [ ] Axe not weakened
- [ ] Visual changes align with this system

## F6. Reference hierarchy

1. Business/API/security/permission correctness.
2. Current source code contract for an existing component.
3. `docs/design-system-catalog.md`, `docs/design-system.md`, `docs/design-tokens.md`.
4. This Design System 2.0 for visual/product composition.
5. Existing feature implementation that has not yet migrated.
6. Attio/Linear/Twenty/Airtable/Primer inspiration.

**External inspiration never overrides accessibility, correctness, data integrity or domain behavior.**

---

# APPENDIX A — AI QUICK LOOKUP

| Need                                                 | Use                                                                  |
| ---------------------------------------------------- | -------------------------------------------------------------------- |
| Need a normal text/email/tel/search/date input       | `app-text-field`                                                     |
| Need long text                                       | `app-textarea-field`                                                 |
| Need single select                                   | `app-select-field`                                                   |
| Need boolean checkbox                                | `app-checkbox-field`                                                 |
| Need money entry                                     | `app-money-input`                                                    |
| Need currency choice                                 | `app-currency-select`                                                |
| Need CRM owner choice                                | `app-owner-select`                                                   |
| Need rich formatted content                          | `app-rich-text-editor` + `app-rich-content`                          |
| Need list/table shell                                | `app-data-table-shell`                                               |
| Need filters                                         | `app-filter-bar`                                                     |
| Need sortable table header                           | `th[app-sortable-header]`                                            |
| Need page title/actions                              | `app-page-header`                                                    |
| Need 360 tabs                                        | `app-entity-tabs`                                                    |
| Need empty/error/loading region                      | `app-empty-state` / `app-error-state` / `app-loading-state`          |
| Need predictable-shape loading                       | `app-skeleton`                                                       |
| Need persistent regional warning/info                | `app-inline-message`                                                 |
| Need transient confirmation                          | `ToastService`                                                       |
| Need destructive confirmation                        | `app-confirm-dialog`                                                 |
| Need overlay focus behavior                          | `appOverlayHost`                                                     |
| Need domain status                                   | Search domain wrapper → delegates to `app-status-pill`               |
| Need money/date display                              | `app-money-value` / `app-date-time-value`                            |
| Need owner/entity identity                           | `app-owner-avatar` / `app-entity-avatar`                             |
| Need contact communication consent                   | `app-communication-preferences-panel`                                |
| Need contact/company important dates                 | `app-important-dates-panel`                                          |
| Need generic Switch/Radio/MultiSelect/CommandPalette | NOT CONFIRMED shared primitive → search source; do not invent import |

# APPENDIX B — VISUAL CATALOG CONTRACT

`BETRE_CRM_DESIGN_VISUAL.html` is a **human + AI visual reference**, not production code. It must:

- show status badges for EXISTING vs APPROVED PATTERN vs PROPOSED;
- show both Dark and Light semantic themes;
- display complete primitive states, not only “happy path”;
- show composition examples using the same primitives;
- never imply a static mock component exists in Angular when it does not;
- keep component names/selectors/source paths visible next to the visual sample.

**One product. One source hierarchy. One component grammar.**
