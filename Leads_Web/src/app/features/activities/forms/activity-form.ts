import { FormControl, FormGroup, Validators } from '@angular/forms';

import type { ActivityUpsertRequest } from '@core/api/generated';

import {
  type ActivityPriority,
  type ActivityRecurrence,
  type ActivityType,
  type EntityLinkValue,
} from '../models/activities.models';
import { zonedInputToUtc } from '../utils/activity-time-zone.utils';

/**
 * O formulário de atividade, numa definição só.
 *
 * A página completa e o Quick Create usam este grupo e este construtor de payload. O fuso é a
 * razão principal: o instante enviado depende do relógio em que a pessoa marcou, e uma segunda
 * conversão escrita à mão em outra tela erraria em silêncio — "reunião às 9h" marcada de
 * Lisboa vira 5h aqui, e ninguém desconfia até alguém faltar.
 */
/** Nenhum vínculo escolhido. O contexto do Quick Create preenche o que a origem já sabe. */
export function emptyLinks(): EntityLinkValue {
  return { leadId: '', companyId: '', contactId: '', opportunityId: '' };
}

export function createActivityForm() {
  return new FormGroup({
    type: new FormControl<ActivityType>('Task', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    subject: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    body: new FormControl('', { nonNullable: true }),
    occurredAt: new FormControl('', { nonNullable: true }),
    dueAt: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    ownerUserId: new FormControl('', { nonNullable: true }),
    link: new FormControl<EntityLinkValue>(emptyLinks(), { nonNullable: true }),

    /** Rótulo livre do tipo. O filtro e o relatório continuam usando `type`. */
    customLabel: new FormControl('', { nonNullable: true }),
    priority: new FormControl<ActivityPriority>('Normal', { nonNullable: true }),
    startAt: new FormControl('', { nonNullable: true }),
    endAt: new FormControl('', { nonNullable: true }),
    isAllDay: new FormControl(false, { nonNullable: true }),
    recurrence: new FormControl<ActivityRecurrence>('None', { nonNullable: true }),
    recurrenceInterval: new FormControl(1, { nonNullable: true }),
    recurrenceUntil: new FormControl('', { nonNullable: true }),
  });
}

export type ActivityForm = ReturnType<typeof createActivityForm>;

export function toActivityRequest(
  value: ReturnType<ActivityForm['getRawValue']>,
  timeZoneId: string,
): ActivityUpsertRequest {
  return {
    type: value.type,
    subject: value.subject,
    body: value.body || null,
    customLabel: value.customLabel || null,
    priority: value.priority,
    occurredAt: zonedInputToUtc(value.occurredAt, timeZoneId),
    dueAt: zonedInputToUtc(value.dueAt, timeZoneId),
    startAt: zonedInputToUtc(value.startAt, timeZoneId),
    endAt: zonedInputToUtc(value.endAt, timeZoneId),
    isAllDay: value.isAllDay,

    // O fuso vai junto com o instante: o instante diz quando, e o fuso diz em que relógio a
    // combinação foi feita. Sem ele, "reunião às 9h" marcada de Lisboa vira 5h aqui.
    timeZoneId,
    recurrence: value.recurrence,
    recurrenceInterval: value.recurrence === 'None' ? 1 : Number(value.recurrenceInterval) || 1,
    recurrenceUntil: zonedInputToUtc(value.recurrenceUntil, timeZoneId),
    ownerUserId: value.ownerUserId || null,
    leadId: value.link.leadId || null,
    companyId: value.link.companyId || null,
    contactId: value.link.contactId || null,
    opportunityId: value.link.opportunityId || null,
  };
}
