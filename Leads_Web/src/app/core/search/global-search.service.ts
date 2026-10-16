import { HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import type { Observable } from 'rxjs';

import { ApiApiService } from '@core/api/generated/services/api-api.service';
import type { GlobalSearchResponseDto } from '@core/api/generated';
import { SKIP_GLOBAL_LOADING } from '@core/loading/skip-global-loading.context';

/**
 * A busca global, pelo cliente gerado.
 *
 * Antes este serviço chamava `HttpClient` direto e declarava os seus próprios tipos. O
 * resultado ficou invisível para o compilador: quando a API passou a devolver `entityType`,
 * `actionUrl` e `matches` no lugar de `type`, nada quebrou na compilação — a tela só teria
 * parado de encontrar qualquer coisa em produção.
 */
@Injectable({ providedIn: 'root' })
export class GlobalSearchService {
  private readonly api = inject(ApiApiService);

  search(query: string, limit = 15): Observable<GlobalSearchResponseDto> {
    return this.api.globalSearch(
      { query, limit },
      // A busca dispara a cada tecla: a barra de carregamento global piscaria sem parar.
      new HttpContext().set(SKIP_GLOBAL_LOADING, true),
    );
  }
}
