/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { CommercialAgreementDto } from '../../models/commercial-agreement-dto';
import { CommercialAgreementLegalDocumentRequest } from '../../models/commercial-agreement-legal-document-request';

export interface AttachCommercialAgreementLegalDocument$Params {
  id: string;
      body: CommercialAgreementLegalDocumentRequest
}

export function attachCommercialAgreementLegalDocument(http: HttpClient, rootUrl: string, params: AttachCommercialAgreementLegalDocument$Params, context?: HttpContext): Observable<StrictHttpResponse<CommercialAgreementDto>> {
  const rb = new RequestBuilder(rootUrl, attachCommercialAgreementLegalDocument.PATH, 'put');
  if (params) {
    rb.path('id', params.id, {});
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<CommercialAgreementDto>;
    })
  );
}

attachCommercialAgreementLegalDocument.PATH = '/api/v1/commercial-agreements/{id}/legal-document';
