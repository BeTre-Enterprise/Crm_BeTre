/**
 * A cor de uma etapa do funil.
 *
 * A cor deriva da POSIÇÃO da etapa no funil (`sortOrder`), que é dado da própria etapa e não do
 * lugar dela na tela: reordenar o funil em Referências comerciais muda a cor — e deve mudar,
 * porque aqui a cor codifica progressão, não identidade. O que não pode acontecer é a cor
 * depender do índice da coluna renderizada, como acontecia antes: bastava uma etapa vazia ser
 * filtrada para todas as outras trocarem de cor.
 *
 * A paleta são tokens (`--color-stage-*`), não hex. O array anterior vivia dentro do componente
 * de kanban e escapava do gate de cores, que só varre `.scss` — uma cor fixa em TypeScript é tão
 * cega ao tema quanto uma cor fixa em CSS, só que ninguém olha.
 *
 * LIMITE CONHECIDO. A listagem de oportunidades não recebe a ordem da etapa: o DTO da linha traz
 * `stageId` e `stageName`, e mais nada. Para o badge da lista repetir exatamente a cor do board
 * seria preciso ou a etapa carregar a própria cor (campo no domínio, escolhido em Referências
 * comerciais) ou a lista carregar as etapas só para descobrir a ordem — uma requisição inteira
 * para pintar um badge, e duplicada, já que o seletor de etapa do filtro dessa mesma tela já
 * chama o endpoint. Nenhuma das duas é decisão de CSS, então a lista mantém o badge neutro e a
 * escolha fica registrada aqui em vez de virar um `stageId.hashCode() % 7` que colide entre
 * etapas visíveis na mesma tela.
 */
export const STAGE_COLOR_SLOTS = 7;

/** `var(--color-stage-N)` para a etapa na posição informada do funil. */
export function stageColorVar(sortOrder: number | null | undefined): string {
  if (sortOrder === null || sortOrder === undefined) return 'var(--color-text-faint)';
  const slot = (Math.abs(Math.trunc(sortOrder)) % STAGE_COLOR_SLOTS) + 1;
  return `var(--color-stage-${slot})`;
}

/** A mesma cor em versão translúcida, para fundo de realce. */
export function stageHazeVar(sortOrder: number | null | undefined): string {
  if (sortOrder === null || sortOrder === undefined) return 'var(--color-surface-elev)';
  const slot = (Math.abs(Math.trunc(sortOrder)) % STAGE_COLOR_SLOTS) + 1;
  return `var(--color-stage-${slot}-haze)`;
}
