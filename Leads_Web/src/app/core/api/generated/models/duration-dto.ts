/* eslint-disable */

/**
 * Media, mediana e tamanho da amostra. A mediana vem junto porque a media de ciclo mente
 * com facilidade: um negocio parado dois anos desloca a media de toda a equipe. Tudo nulo
 * com amostra vazia — zero dias afirmaria "fecha no mesmo dia".
 */
export interface DurationDto {
  averageDays?: number | null;
  medianDays?: number | null;
  sampleSize: number;
}
