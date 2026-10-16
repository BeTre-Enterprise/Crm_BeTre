/* eslint-disable */

import { DimensionSliceDto } from '../models/dimension-slice-dto';
import { DurationDto } from '../models/duration-dto';
import { RateDto } from '../models/rate-dto';
export interface ConversionAnalyticsDto {
  disqualificationReasons: Array<DimensionSliceDto>;
  from?: string | null;
  generatedAtUtc: string;

  /**
   * Denominador sao os leads **criados** no periodo, e nao os convertidos nele: "de
   * cada dez leads que chegaram, quantos viraram negocio" e a pergunta.
   */
  leadConversion: RateDto;
  lossRate: RateDto;
  lossReasons: Array<DimensionSliceDto>;
  lostCount: number;
  proposalsExpired: number;
  proposalsPending: number;

  /**
   * So negocios ganhos. Um perdido em uma semana encurtaria o ciclo sem ninguem ter
   * vendido mais rapido.
   */
  salesCycle: DurationDto;

  /**
   * Negocios abertos sem nenhuma atividade futura marcada. "Parado" e a ausencia de
   * proximo passo, nao a idade do registro.
   */
  stalledCount: number;
  timeZoneId: string;
  to?: string | null;
  winRate: RateDto;
  wonCount: number;
  wonValue: number;
}
