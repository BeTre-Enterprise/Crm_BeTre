/* eslint-disable */

import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { filter, map } from 'rxjs/operators';
import { StrictHttpResponse } from '../../strict-http-response';
import { RequestBuilder } from '../../request-builder';

import { NoteCreateRequest } from '../../models/note-create-request';
import { NoteDto } from '../../models/note-dto';

export interface CreateNote$Params {
      body: NoteCreateRequest
}

export function createNote(http: HttpClient, rootUrl: string, params: CreateNote$Params, context?: HttpContext): Observable<StrictHttpResponse<NoteDto>> {
  const rb = new RequestBuilder(rootUrl, createNote.PATH, 'post');
  if (params) {
    rb.body(params.body, 'application/json');
  }

  return http.request(
    rb.build({ responseType: 'json', accept: 'application/json', context })
  ).pipe(
    filter((r: any): r is HttpResponse<any> => r instanceof HttpResponse),
    map((r: HttpResponse<any>) => {
      return r as StrictHttpResponse<NoteDto>;
    })
  );
}

createNote.PATH = '/api/v1/notes';
