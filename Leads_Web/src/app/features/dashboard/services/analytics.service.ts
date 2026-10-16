import { inject, Injectable } from '@angular/core';
import { forkJoin, type Observable } from 'rxjs';

import type {
  AnalyticsConversion$Params,
  AnalyticsPipeline$Params,
  ConversionAnalyticsDto,
  PipelineAnalyticsDto,
} from '@core/api/generated';
import { ApiApiService } from '@core/api/generated';
import { UserPreferencesService } from '@core/preferences/user-preferences.service';

export interface AnalyticsFilters {
  readonly from?: string | null;
  readonly to?: string | null;
  readonly ownerId?: string | null;
  readonly sourceId?: string | null;
  readonly categoryId?: string | null;
}

export interface CommercialAnalytics {
  readonly pipeline: PipelineAnalyticsDto;
  readonly conversion: ConversionAnalyticsDto;
}

/**
 * As métricas de gestão, como o servidor as calculou.
 *
 * Este serviço **não faz conta**. Ele monta os parâmetros, chama e devolve. Recalcular aqui
 * criaria uma segunda resposta para o mesmo número, e a divergência entre as duas só
 * apareceria na reunião de fechamento — quando ninguém mais sabe qual estava certa.
 */
@Injectable({ providedIn: 'root' })
export class AnalyticsService {
  private readonly api = inject(ApiApiService);
  private readonly preferences = inject(UserPreferencesService);

  /**
   * As duas leituras juntas, porque o Painel precisa das duas.
   *
   * São dois endpoints e não um monolito: um relatório de conversão não precisa carregar o
   * funil inteiro. Aqui elas viajam em paralelo, e o Painel espera as duas.
   */
  load(filters: AnalyticsFilters): Observable<CommercialAnalytics> {
    const params = this.toParams(filters);

    return forkJoin({
      pipeline: this.api.analyticsPipeline(params),
      conversion: this.api.analyticsConversion(params as AnalyticsConversion$Params),
    });
  }

  private toParams(filters: AnalyticsFilters): AnalyticsPipeline$Params {
    return {
      from: filters.from || undefined,
      to: filters.to || undefined,
      ownerId: filters.ownerId || undefined,
      sourceId: filters.sourceId || undefined,
      categoryId: filters.categoryId || undefined,

      // O fuso vai no pedido: "este mês" é fronteira de calendário, e sem ele o relatório e a
      // tela discordam por alguns negócios todo mês.
      timeZoneId: this.preferences.preferences().timeZone,
    };
  }
}
