/* eslint-disable */

import { DurationDto } from '../models/duration-dto';
import { RateDto } from '../models/rate-dto';
export interface StageThroughputDto {
  advanceRate: RateDto;
  advancedInPeriod: number;
  enteredInPeriod: number;
  openCount: number;
  openValue: number;
  sortOrder: number;
  stageId: string;
  stageName: string;

  /**
   * Vem do historico de etapas, nao do estado atual: o estado atual sabe apenas ha
   * quanto tempo o negocio esta onde esta, e as etapas por onde passou ficariam
   * invisiveis. Passagem ainda em curso nao entra — conta-la faria a media mudar de
   * valor a cada abertura do painel, sem nada ter acontecido.
   */
  timeInStage: DurationDto;
}
