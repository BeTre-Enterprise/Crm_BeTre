# Polimento operacional, acessibilidade e responsividade

Este guia registra os criterios minimos adotados na FE-028 para manter o CRM confortavel, consistente e previsivel em uso diario.

## Estados de tela

Todas as telas operacionais devem tratar:

- `loading`: usar `LoadingState` ou estado equivalente, sem deixar tabela/formulario piscando com dados antigos.
- `empty`: usar `EmptyState` com mensagem util e, quando fizer sentido, acao primaria.
- `error`: usar `ErrorState` ou toast com mensagem clara. Erros de API devem preservar a tela navegavel.
- `success`: usar toast curto e objetivo para acoes concluidas.
- `disabled`: botoes e campos desabilitados devem manter contraste suficiente e nao mudar layout.

## Acessibilidade basica

Checklist minimo para componentes e paginas:

- foco visivel em links, botoes, inputs, selects, textareas e elementos focaveis.
- ordem de tabulacao natural, seguindo a leitura da pagina.
- botoes iconicos ou ambiguos com `aria-label`.
- regioes rolaveis de tabela com foco e label quando houver overflow horizontal.
- estados de erro importantes usando `role="alert"` ou feedback equivalente.
- labels associados aos campos; nao depender apenas de placeholder.
- contraste de texto e controles coerente com o tema BeTre.

## Responsividade operacional

O app continua desktop-first, mas deve funcionar bem em notebook e tablet:

- tabelas devem rolar horizontalmente quando necessario, sem sobrepor sidebar/header.
- filtros devem quebrar em uma coluna quando a largura nao comportar grade.
- botoes de filtro e paginacao devem poder ocupar largura total em telas menores.
- headers de pagina devem permitir quebra de texto e nao empurrar acoes para fora do viewport.
- cards e estados vazios devem usar `overflow-wrap` para nomes longos, emails, URLs e IDs.

## Query params e filtros

Convencao para listas filtraveis:

- filtros relevantes devem viver em query params.
- reload deve preservar filtros, pagina, page size e sort quando aplicavel.
- filtros vazios devem ser enviados como `null` para limpar a URL.
- usar `cleanQueryParams` em `src/app/shared/utils/query-param.utils.ts` quando a tela usa `queryParamsHandling: 'merge'`.
- `Buscar` deve resetar `page` para `1`.
- `Limpar` deve remover filtros de dominio e manter apenas contexto tecnico necessario.

## Feedbacks de acao

Padrao esperado:

- sucesso: toast curto, sem modal.
- erro de validacao: erro por campo quando o backend retornar shape mapeavel.
- conflito/concorrencia: mensagem clara pedindo recarregar ou revisar dados.
- acao sensivel: `ConfirmDialog` antes de executar.
- permissao insuficiente: esconder/desabilitar acao quando previsivel e manter fallback 403.

## Checklist visual por tela

Antes de fechar uma feature, revisar:

- Header: titulo, subtitulo, acoes e breadcrumbs cabem em notebook.
- Filtros: `Buscar` e `Limpar` funcionam, persistem query params e nao deixam parametros vazios.
- Tabela/lista: loading, empty, error, paginacao e sort nao quebram layout.
- Formularios: labels visiveis, erros por campo, botoes desabilitados em submit e foco claro.
- Detalhe: nomes longos, emails, URLs e status nao estouram containers.
- RBAC: role `Leitura` nao ve acoes de escrita.
- Teclado: fluxo principal pode ser operado com Tab/Enter nos controles esperados.
