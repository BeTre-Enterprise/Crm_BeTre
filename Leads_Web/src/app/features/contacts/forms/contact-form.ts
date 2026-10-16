import { FormControl, FormGroup, Validators } from '@angular/forms';

import type { ContactUpsertRequest } from '@core/api/generated';
import { brazilianPhoneValidator } from '@shared/utils/br-input-utils';

/**
 * O formulário de contato, numa definição só.
 *
 * A página completa e o Quick Create usam este grupo e este construtor de payload — inclusive
 * a divisão dos e-mails adicionais, que é regra de formato e não de tela: escrita duas vezes,
 * uma das duas aceitaria um separador que a outra recusa.
 */
export function createContactForm() {
  return new FormGroup({
    companyId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    email: new FormControl('', { nonNullable: true, validators: [Validators.email] }),
    additionalEmails: new FormControl('', { nonNullable: true }),
    phone: new FormControl('', { nonNullable: true, validators: [brazilianPhoneValidator] }),
    whatsApp: new FormControl('', { nonNullable: true, validators: [brazilianPhoneValidator] }),
    title: new FormControl('', { nonNullable: true }),
    isPrimary: new FormControl(false, { nonNullable: true }),
    notes: new FormControl('', { nonNullable: true }),
    ownerUserId: new FormControl('', { nonNullable: true }),
    rowVersion: new FormControl('', { nonNullable: true }),
  });
}

export type ContactForm = ReturnType<typeof createContactForm>;

export function toContactRequest(
  value: ReturnType<ContactForm['getRawValue']>,
): ContactUpsertRequest {
  return {
    companyId: value.companyId,
    name: value.name,
    email: value.email || null,
    additionalEmails: value.additionalEmails
      .split(/[\n,;]+/)
      .map((email) => email.trim())
      .filter(Boolean),
    phone: value.phone || null,
    whatsApp: value.whatsApp || null,
    title: value.title || null,
    isPrimary: value.isPrimary,
    notes: value.notes || null,
    ownerUserId: value.ownerUserId || null,
    rowVersion: value.rowVersion || null,
  };
}

export function toContactDuplicateQuery(
  value: ReturnType<ContactForm['getRawValue']>,
  excludeId?: string,
) {
  return {
    companyId: value.companyId,
    name: value.name.trim() || undefined,
    email: value.email.trim() || undefined,
    phone: value.phone.trim() || undefined,
    whatsApp: value.whatsApp.trim() || undefined,
    excludeId,
  };
}
