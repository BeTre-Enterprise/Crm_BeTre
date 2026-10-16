/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { ConversionAnalyticsDto } from '../../models/conversion-analytics-dto';

export interface AnalyticsConversion$Params {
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

export function analyticsConversion(http: HttpClient, rootUrl: string, params?: AnalyticsConversion$Params, context?: HttpContext): Observable<StrictHttpResponse<ConversionAnalyticsDto>> {
  const rb = new RequestBuilder(rootUrl, analyticsConversion.PATH, 'get');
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
      return r as StrictHttpResponse<ConversionAnalyticsDto>;
    })
  );
}

analyticsConversion.PATH = '/api/v1/analytics/conversion';
