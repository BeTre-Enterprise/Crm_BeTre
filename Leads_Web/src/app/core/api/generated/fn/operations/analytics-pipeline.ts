/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { PipelineAnalyticsDto } from '../../models/pipeline-analytics-dto';

export interface AnalyticsPipeline$Params {
  from?: string;
  to?: string;
  ownerId?: string;
  sourceId?: string;
  categoryId?: string;

/**
 * Fuso em que o periodo e interpretado. "Este mes" e uma fronteira de calendario, nao
 * um intervalo de instantes: um negocio ganho as 22h de 31 de janeiro em Sao Paulo
 * pertence a janeiro, e o mesmo instante em UTC ja e fevereiro. Padrao
 * `America/Sao_Paulo`; identificador desconhecido cai no padrao em vez de recusar a
 * leitura.
 */
  timeZoneId?: string;
}

export function analyticsPipeline(http: HttpClient, rootUrl: string, params?: AnalyticsPipeline$Params, context?: HttpContext): Observable<StrictHttpResponse<PipelineAnalyticsDto>> {
  const rb = new RequestBuilder(rootUrl, analyticsPipeline.PATH, 'get');
  if (params) {
    rb.query('from', params.from, {});
    rb.query('to', params.to, {});
    rb.query('ownerId', params.ownerId, {});
    rb.query('sourceId', params.sourceId, {});
    rb.query('categoryId', params.categoryId, {});
    rb.query('timeZoneId', params.timeZoneId, {});
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<PipelineAnalyticsDto>;
    })
  );
}

analyticsPipeline.PATH = '/api/v1/analytics/pipeline';
