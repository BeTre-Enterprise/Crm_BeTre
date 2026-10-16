import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiApiService } from '@core/api/generated';

import type { EntityContext, EntityNote, EntityNotePage } from '../models/entity-context.model';

@Injectable({ providedIn: 'root' })
export class EntityNotesService {
  private readonly api = inject(ApiApiService);

  list(context: EntityContext, page = 1, pageSize = 20): Observable<EntityNotePage> {
    return this.api.listNotes({
      entityType: context.entityType,
      entityId: context.entityId,
      page,
      pageSize,
    });
  }

  create(context: EntityContext, text: string): Observable<EntityNote> {
    return this.api.createNote({
      body: {
        entityType: context.entityType,
        entityId: context.entityId,
        text,
      },
    });
  }
}
