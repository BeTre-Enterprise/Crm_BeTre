import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import type { LeadWhatsAppMessage, LeadWhatsAppStatus } from '@core/api/generated';
import { LeadsApiService } from '@core/api/generated';

export type { LeadWhatsAppMessage, LeadWhatsAppStatus };

/** Conversa do WhatsApp do lead: histórico e resposta pelo número da BeTre. */
@Injectable({ providedIn: 'root' })
export class LeadWhatsAppService {
  private readonly api = inject(LeadsApiService);

  status(leadId: string): Observable<LeadWhatsAppStatus> {
    return this.api.getLeadWhatsApp({ id: leadId });
  }

  send(leadId: string, text: string): Observable<LeadWhatsAppMessage> {
    return this.api.sendLeadWhatsAppMessage({ id: leadId, body: { text } });
  }
}
