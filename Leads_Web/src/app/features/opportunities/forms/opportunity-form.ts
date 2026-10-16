import { FormControl, FormGroup, Validators } from '@angular/forms';

import type {
  OpportunityRevenueRecurrence,
  OpportunityUpsertRequest,
} from '../models/opportunities.models';

/**
 * O formulário de oportunidade, numa definição só.
 *
 * A página completa e o Quick Create usam este grupo e este construtor de payload. A
 * probabilidade é a razão de peso: a tela mostra 0–100 e a API guarda 0–1, e a divisão por 100
 * escrita em dois lugares vira duas verdades — foi exatamente esse o defeito das propostas,
 * onde a tela dividia ao salvar e multiplicava ao carregar, escondendo o erro de si mesma.
 */
export function createOpportunityForm() {
  return new FormGroup({
    title: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    companyId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    primaryContactId: new FormControl('', { nonNullable: true }),
    stageId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    ownerUserId: new FormControl('', { nonNullable: true }),
    categoryId: new FormControl('', { nonNullable: true }),
    expectedValue: new FormControl<number | null>(null),
    revenueRecurrence: new FormControl<OpportunityRevenueRecurrence>('OneTime', {
      nonNullable: true,
    }),
    probability: new FormControl<number | null>(null, {
      validators: [Validators.min(0), Validators.max(100)],
    }),
    expectedCloseDate: new FormControl('', { nonNullable: true }),
    rowVersion: new FormControl('', { nonNullable: true }),
  });
}

export type OpportunityForm = ReturnType<typeof createOpportunityForm>;

/** A tela fala em porcentagem; a API guarda fração. A conversão mora aqui, uma vez só. */
export function fromPercent(value: number | null | undefined): number | null {
  return value === null || value === undefined ? null : Number(value) / 100;
}

export function toPercent(value: number | null | undefined): number | null {
  return value === null || value === undefined ? null : Number(value) * 100;
}

export function toOpportunityRequest(
  value: ReturnType<OpportunityForm['getRawValue']>,
): OpportunityUpsertRequest {
  return {
    title: value.title,
    companyId: value.companyId,
    primaryContactId: value.primaryContactId || null,
    ownerUserId: value.ownerUserId || null,
    categoryId: value.categoryId || null,
    stageId: value.stageId,
    expectedValue: value.expectedValue,
    revenueRecurrence: value.revenueRecurrence,
    probability: fromPercent(value.probability),
    expectedCloseDate: value.expectedCloseDate || null,
    rowVersion: value.rowVersion || null,
  };
}
