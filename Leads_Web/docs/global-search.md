# Busca global no Web

A paleta de comandos é o único lugar do CRM que busca em tudo. Abre por `Ctrl/Cmd + K`, por
`/`, ou clicando na caixa do cabeçalho.

## O que a tela decide, e o que ela não decide

| Decisão | Onde mora |
| --- | --- |
| Quem pode ver cada tipo | **API** — `search.read` abre a caixa, não o conteúdo |
| Ordem dos resultados | **API** — a tela agrupa por tipo preservando a ordem recebida |
| Rota de cada resultado | **API**, em `actionUrl` |
| Rótulo e ícone por tipo | Tela (`global-search-types.ts`) |
| Destaque do trecho que bateu | Tela, a partir do termo digitado |

A tela **não tem fórmula de ranking**. Uma segunda fórmula aqui divergiria da primeira no dia
seguinte, e ninguém saberia qual das duas está certa.

A tela **não monta rota**. Quando montava, três tipos apontavam para caminhos que o roteador
não tem: `/app/admin/users/{id}`, `/app/reference-catalogs/opportunity-stages/{id}` e
`.../opportunity-categories/{id}` levavam a 404 — o que parece registro apagado.

O mapa de rótulos é um `Record<GlobalSearchEntityType, string>`: no dia em que a API
acrescentar um tipo, a compilação falha, em vez de a tela cair num `default` silencioso e
mostrar um resultado sem nome.

## Teclado

| Tecla | O que faz |
| --- | --- |
| `Ctrl/Cmd + K`, `/` | abre |
| `↑` `↓` | anda pelos resultados, circulando nas pontas |
| `Home` `End` | primeiro e último |
| `Enter` | abre o resultado ativo |
| `Esc` | fecha e devolve o foco a quem abriu |

O primeiro resultado já nasce ativo: quem digitou e apertou `Enter` espera abrir o melhor
resultado, não escolher nada. O foco fica no campo o tempo todo e a lista é anunciada por
`aria-activedescendant` — mover o foco item a item obrigaria a voltar ao campo para continuar
digitando.

Antes, a lista do cabeçalho tinha `aria-selected="false"` fixo em todos os itens, seta não
fazia nada e `Enter` não abria nada: quem não usa mouse não usava a busca.

## Estados

Cada um diz uma coisa diferente, e trocar um pelo outro engana:

- **Termo curto** — a API não consulta abaixo de duas letras; a tela nem pergunta.
- **Buscando** — só enquanto não há nada desenhado.
- **Nenhum resultado** — a busca funcionou e não achou.
- **Falhou** — a busca não aconteceu. Desenhar isso como "nenhum resultado" faria a pessoa
  concluir que o registro sumiu.
- **Tipo omitido por permissão** — `skippedForPermission` vira uma linha discreta no rodapé.
  Silêncio seria indistinguível de ausência.

## Requisições

`debounceTime(220)` e `switchMap`: uma busca por rajada de digitação, e a resposta de um termo
já abandonado nunca chega a ser desenhada sobre o termo novo.

## Nada é guardado

Não há histórico de recentes. Fechar a paleta zera termo e resultados, então não existe o que
vazar de um usuário para o próximo na mesma máquina. Se um dia houver recentes, eles precisam
morrer no logout — e essa é a razão de não existirem hoje.

## Destaque do trecho que bateu

O título é partido em três — antes, o trecho, o resto — e renderizado como três elementos
colados. A versão com `@for` e `@if` dentro fazia o Angular colapsar as quebras de linha do
template em espaços de verdade: "Segredo Ltda" saía escrito "Seg redo Ltda", no texto e no
leitor de tela.

## Carregamento

A paleta está atrás de um `@defer (when paletteOpen())`. O cabeçalho carrega em toda tela, e
sem isso arrastaria o componente inteiro para o pacote inicial, que já está acima do orçamento.
