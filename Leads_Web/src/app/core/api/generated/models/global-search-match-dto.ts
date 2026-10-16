/* eslint-disable */

/**
 * Onde o termo bateu. Sem isso, quem busca "silva" e recebe uma oportunidade chamada
 * "Projeto BI" nao entende por que ela apareceu — o nome do contato bateu, e o resultado
 * nao contava isso.
 */
export interface GlobalSearchMatchDto {

  /**
   * Rotulo do campo que bateu, ja em portugues (ex.: "Contato", "CNPJ").
   */
  field: string;

  /**
   * O trecho que bateu, como esta armazenado.
   */
  value: string;
}
