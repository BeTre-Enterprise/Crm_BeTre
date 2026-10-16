import type { ParamMap } from '@angular/router';

/**
 * O estado de uma listagem lido da URL, com todo valor hostil virando o padrão.
 *
 * A URL é entrada de fora: qualquer pessoa pode editá-la, um link antigo pode carregar uma
 * coluna que não existe mais, e um favorito pode ter sido salvo antes de um filtro sumir. Cada
 * listagem escrevia a sua própria leitura, e quase todas escreviam a mesma errada:
 *
 * ```ts
 * this.currentPage = Number(params.get('page') || 1);   // 'abc' → NaN
 * this.pageSize = Number(params.get('pageSize') || 20); // '999999' → 999999
 * this.sortBy = params.get('sortBy') || 'name';         // qualquer texto vai para a API
 * ```
 *
 * `NaN` viajava até a chamada; `pageSize` não tinha teto; e `sortBy` era um texto livre que o
 * TypeScript aceitava por causa de um `as` — o cast dizia ao compilador que a coluna era
 * válida, e a URL decidia que não. `audit-logs-list` já tinha a leitura certa escrita à mão,
 * e ninguém mais a usou.
 *
 * Estas funções são a leitura certa, uma vez só.
 */

export const DEFAULT_PAGE_SIZE = 20;

/**
 * Teto de itens por página.
 *
 * Não é preferência: é o que impede uma URL de pedir a tabela inteira numa requisição.
 */
export const MAX_PAGE_SIZE = 100;

export function pageFromUrl(params: ParamMap): number {
  return positiveIntegerOr(params.get('page'), 1);
}

export function pageSizeFromUrl(params: ParamMap, fallback = DEFAULT_PAGE_SIZE): number {
  return Math.min(positiveIntegerOr(params.get('pageSize'), fallback), MAX_PAGE_SIZE);
}

export interface ListSort<TColumn extends string> {
  readonly sortBy: TColumn;
  readonly sortDir: 'asc' | 'desc';
}

/**
 * A ordenação pedida pela URL, restrita às colunas que a listagem realmente ordena.
 *
 * A lista de colunas permitidas é o ponto: sem ela, `?sortBy=passwordHash` chegava à API como
 * um pedido legítimo, e o que acontecia dali em diante era assunto do backend. Uma coluna
 * removida numa versão anterior também cai aqui, em vez de virar erro numa tela que o usuário
 * abriu por um link antigo.
 */
export function sortFromUrl<TColumn extends string>(
  params: ParamMap,
  allowed: readonly TColumn[],
  fallback: ListSort<TColumn>,
): ListSort<TColumn> {
  const requested = params.get('sortBy');
  const column = allowed.find((candidate) => candidate === requested);
  const direction = params.get('sortDir');

  return {
    sortBy: column ?? fallback.sortBy,
    // Só a URL que pede explicitamente o contrário do padrão muda a direção. Texto qualquer
    // cai no padrão, e não em `asc` fixo: uma listagem que ordena por data quer a mais recente
    // primeiro, e voltar para `asc` calada é a lista de trás para a frente.
    sortDir: direction === 'asc' || direction === 'desc' ? direction : fallback.sortDir,
  };
}

/**
 * O destino de volta depois do login, quando ele é de dentro do CRM.
 *
 * `returnUrl` vem da barra de endereços, e é a única entrada que decide para onde a sessão
 * recém-autenticada vai. Um caminho começando com `//` é um endereço de outro host para o
 * navegador; `http://` também. Nenhum dos dois é uma tela deste produto.
 */
export function internalReturnUrl(value: string | null | undefined, fallback = '/'): string {
  if (!value) return fallback;
  if (!value.startsWith('/')) return fallback;
  if (value.startsWith('//')) return fallback;
  // `/\evil.com` é lido como `//evil.com` por alguns navegadores.
  if (value.startsWith('/\\')) return fallback;
  return value;
}

function positiveIntegerOr(value: string | null, fallback: number): number {
  const parsed = Number(value);
  if (!Number.isInteger(parsed) || parsed < 1) return fallback;
  return parsed;
}
