import { Component, input } from '@angular/core';

import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import type { UserAccessEvent } from '../../models/admin-users.models';

/**
 * Histórico de acesso da conta, em frases.
 *
 * Sai da auditoria — é lá que o backend registra a mudança — mas não é a auditoria. O
 * `AuditLog` guarda before/after, IP, request id e trace: material para reconstituir um
 * incidente. Aqui a pergunta é outra: quem podia o quê, e desde quando. Jogar o registro
 * técnico nesta tela seria oferecer o dump e chamar de histórico.
 *
 * Quem precisa do registro completo abre a auditoria, com `audit.read`.
 */
@Component({
  selector: 'app-user-access-history',
  imports: [DateTimePipe],
  templateUrl: './user-access-history.html',
  styleUrl: './user-access-history.scss',
})
export class UserAccessHistory {
  readonly events = input.required<readonly UserAccessEvent[]>();
  readonly loading = input(false);
  /** Quando a sessão não pode ler auditoria, o painel diz isso em vez de parecer vazio. */
  readonly unavailable = input(false);
}
