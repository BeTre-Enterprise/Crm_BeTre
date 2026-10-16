import { FormControl, FormGroup, Validators } from '@angular/forms';

import type { CompanyUpsertRequest } from '@core/api/generated';
import { cnpjValidator } from '@shared/utils/br-input-utils';

/**
 * O formulário de empresa, numa definição só.
 *
 * A página completa e o Quick Create usam **este** grupo e **este** construtor de payload. Se
 * o rápido tivesse os seus próprios controles, teria também os seus próprios validadores — e
 * o dia em que o CNPJ ganhasse uma regra, uma das duas portas continuaria aceitando o
 * inválido. O rápido apenas desenha menos campos; os que ele não desenha ficam vazios, que é
 * o mesmo que a página completa manda quando a pessoa não os preenche.
 */
export function createCompanyForm() {
  return new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    tradeName: new FormControl('', { nonNullable: true }),
    cnpj: new FormControl('', { nonNullable: true, validators: [cnpjValidator] }),
    website: new FormControl('', { nonNullable: true }),
    industry: new FormControl('', { nonNullable: true }),
    sizeRange: new FormControl('', { nonNullable: true }),
    notes: new FormControl('', { nonNullable: true }),
    ownerUserId: new FormControl('', { nonNullable: true }),
    rowVersion: new FormControl('', { nonNullable: true }),
  });
}

export type CompanyForm = ReturnType<typeof createCompanyForm>;

export function toCompanyRequest(value: ReturnType<CompanyForm['getRawValue']>): CompanyUpsertRequest {
  return {
    name: value.name,
    tradeName: value.tradeName || null,
    cnpj: value.cnpj || null,
    website: value.website || null,
    industry: value.industry || null,
    sizeRange: value.sizeRange || null,
    notes: value.notes || null,
    ownerUserId: value.ownerUserId || null,
    rowVersion: value.rowVersion || null,
  };
}

/** O que o preflight de duplicidade precisa saber, venha de onde vier o formulário. */
export function toCompanyDuplicateQuery(
  value: ReturnType<CompanyForm['getRawValue']>,
  excludeId?: string,
) {
  return {
    cnpj: value.cnpj.trim() || undefined,
    name: value.name.trim() || undefined,
    tradeName: value.tradeName.trim() || undefined,
    website: value.website.trim() || undefined,
    excludeId,
  };
}
