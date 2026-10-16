/* eslint-disable */

import { ImportantDateType } from '../models/important-date-type';
export interface ImportantDateUpsertRequest {
  day: number;

  /**
   * So aceito em `Other`. Em tipo conhecido seria um segundo nome para a mesma coisa.
   */
  label?: string | null;
  month: number;
  source?: string | null;
  type: ImportantDateType;

  /**
   * **Opcional de proposito.** Cumprimentar alguem no aniversario exige dia e mes; a
   * idade da pessoa nao entra na conta. Informe apenas quando houver finalidade real.
   */
  year?: number | null;
}
