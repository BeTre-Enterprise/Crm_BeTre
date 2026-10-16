/* eslint-disable */

import { ImportantDateType } from '../models/important-date-type';
export interface ImportantDateDto {
  companyId?: string | null;
  contactId?: string | null;
  createdAt: string;
  day: number;
  id: string;
  isActive: boolean;
  label?: string | null;
  month: number;

  /**
   * Resolvida pelo servidor. Deixar a tela calcular faria cada consumidor repetir a
   * regra do 29 de fevereiro — que cai em 28/02 nos anos comuns, e nao em 1º de marco.
   */
  nextOccurrence: string;
  source?: string | null;
  type: ImportantDateType;
  updatedAt?: string | null;
  year?: number | null;
}
