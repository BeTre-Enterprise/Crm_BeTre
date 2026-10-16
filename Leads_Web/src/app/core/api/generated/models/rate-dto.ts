/* eslint-disable */

/**
 * Uma taxa e o que a produziu. `value` nulo significa "sem denominador", nao zero — a
 * tela precisa da diferenca para escrever "nenhum negocio fechado no periodo" em vez de
 * "0% de conversao". Numerador e denominador vem juntos porque "38%" nao diz se sao 3 de
 * 8 ou 380 de 1000, e as duas leituras sustentam decisoes diferentes.
 */
export interface RateDto {
  denominator: number;
  numerator: number;
  value?: number | null;
}
