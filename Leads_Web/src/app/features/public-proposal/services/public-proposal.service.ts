import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { PublicProposalsApiService } from '@core/api/generated/services/public-proposals-api.service';
import type {
  PublicProposalDecisionRequest,
  PublicProposalDecisionResultDto,
  PublicProposalDto,
} from '@core/api/generated/models';

/**
 * As três chamadas que a página pública faz.
 *
 * Passa pelo **cliente gerado**, e não por `HttpClient` cru. Não é formalidade: o
 * `ProposalsService` interno fala HTTP à mão com modelos locais, e foi por isso que a rota
 * `return-to-draft`, removida da API na Leads_API#60, continuou sendo chamada por uma tela
 * durante meses sem o build reclamar. Aqui, tirar uma operação do contrato quebra a
 * compilação — que é onde esse tipo de erro custa menos.
 *
 * Nada é guardado no navegador: o token vive na URL que a pessoa recebeu, e persisti-lo em
 * `localStorage` o deixaria num computador compartilhado depois que a aba fechasse.
 */
@Injectable({ providedIn: 'root' })
export class PublicProposalService {
  private readonly api = inject(PublicProposalsApiService);

  view(token: string): Observable<PublicProposalDto> {
    return this.api.viewPublicProposal({ token });
  }

  accept(
    token: string,
    body: PublicProposalDecisionRequest,
  ): Observable<PublicProposalDecisionResultDto> {
    return this.api.acceptPublicProposal({ token, body });
  }

  reject(
    token: string,
    body: PublicProposalDecisionRequest,
  ): Observable<PublicProposalDecisionResultDto> {
    return this.api.rejectPublicProposal({ token, body });
  }
}
