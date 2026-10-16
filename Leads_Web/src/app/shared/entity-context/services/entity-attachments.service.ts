import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiApiService, ApiConfiguration, AttachmentsApiService } from '@core/api/generated';

import type { AttachmentPolicy } from '@core/api/generated';

import type {
  EntityAttachment,
  EntityAttachmentCreateRequest,
  EntityAttachmentPage,
  EntityContext,
} from '../models/entity-context.model';

@Injectable({ providedIn: 'root' })
export class EntityAttachmentsService {
  private readonly api = inject(ApiApiService);
  private readonly attachmentsApi = inject(AttachmentsApiService);
  private readonly http = inject(HttpClient);
  private readonly apiConfiguration = inject(ApiConfiguration);

  /**
   * O que o servidor aceita, de acordo com o servidor.
   *
   * A alternativa era manter uma copia da allowlist aqui — e duas listas divergem no
   * primeiro formato novo, com a divergencia aparecendo como um upload recusado depois de
   * subir o arquivo inteiro.
   */
  policy(): Observable<AttachmentPolicy> {
    return this.attachmentsApi.getAttachmentPolicy();
  }

  list(context: EntityContext, page = 1, pageSize = 20): Observable<EntityAttachmentPage> {
    return this.api.listAttachmentMetadata({
      entityType: context.entityType,
      entityId: context.entityId,
      page,
      pageSize,
    });
  }

  create(
    context: EntityContext,
    body: Omit<EntityAttachmentCreateRequest, 'entityType' | 'entityId'>,
  ): Observable<EntityAttachment> {
    return this.api.createAttachmentMetadata({
      body: {
        ...body,
        entityType: context.entityType,
        entityId: context.entityId,
      },
    });
  }

  upload(
    context: EntityContext,
    file: File,
    details: Pick<EntityAttachmentCreateRequest, 'externalReference' | 'notes'>,
  ): Observable<EntityAttachment> {
    const body = new FormData();
    body.append('entityType', context.entityType);
    body.append('entityId', context.entityId);
    body.append('file', file);

    if (details.externalReference) body.append('externalReference', details.externalReference);
    if (details.notes) body.append('notes', details.notes);

    return this.http.post<EntityAttachment>(
      `${this.apiConfiguration.rootUrl}/api/v1/attachments/upload`,
      body,
    );
  }

  download(attachmentId: string): Observable<Blob> {
    return this.http.get(
      `${this.apiConfiguration.rootUrl}/api/v1/attachments/${attachmentId}/content`,
      {
        responseType: 'blob',
      },
    );
  }
}
