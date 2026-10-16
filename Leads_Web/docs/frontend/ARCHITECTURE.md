# Arquitetura frontend

Atualizado em: 2026-06-19

## Estrutura

```text
src/app/
  core/       auth, guards, API, loading, preferências, tutoriais, navegação
  shared/     UI, dialogs, filtros, tabelas, moeda, RichText e utilitários
  features/   páginas/componentes/services por domínio
  layouts/    shell autenticado, header, sidebar e drawer mobile
```

- Angular 21 standalone; rotas lazy em `app.routes.ts`.
- Backend é autoridade para regras, precificação e ações sensíveis.
- UI: `PageHeader`, filtros/states compartilhados, `DataTableShell`, `ui-button`, badges, avatares e dialogs.
- Monetário: `currency-select` + `money-input`; não duplicar máscaras em features.
- Conteúdo rico: `rich-text-editor` e `rich-content` compartilham allowlist em `rich-html-sanitizer.ts`; o backend sanitiza novamente antes de persistir/renderizar.
- Marca: paths de imagens ficam centralizados em `shared/branding/brand-assets.ts`; componentes não devem repetir strings de assets.
- Loading: interceptor + `global-loading`, com marca/halo centralizados.
- Tutoriais: registry por rota e seletores `data-tour` estáveis.

## Responsividade

- Mobile prioriza cards, dados essenciais e ações grandes; tabelas densas escondem colunas secundárias.
- Detalhes preservam informação completa em rota própria.
- Popovers de perfil/notificações precisam permanecer fecháveis e dentro do viewport.
- Reorder deve ter alternativa por botões no touch; não depender apenas de drag-and-drop.
- Inputs de data, filtros e calendários devem usar componentes/layouts que não extrapolem o container.

## Acoplamentos conhecidos

- Rotas ainda estão centralizadas.
- Alguns selectors de empresa/contato/oportunidade vivem nas features de origem.
- Admin Users consome o client gerado; `UserDto` possui campos invariantes obrigatórios no contrato e adaptação local somente para o model da feature.
