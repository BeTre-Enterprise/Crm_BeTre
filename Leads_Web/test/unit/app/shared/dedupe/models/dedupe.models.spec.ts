import { describe, expect, it } from 'vitest';

import type { DuplicateCandidateDto } from '@core/api/generated';

import {
  dedupeBlocks,
  dedupeConfidenceLabel,
  dedupeConfidenceTone,
  dedupeEntityLabel,
  dedupeEntityRoute,
  dedupeSignalLabel,
  dedupeSignalLabels,
  dedupeTitle,
} from '@shared/dedupe/models/dedupe.models';

function candidate(overrides: Partial<DuplicateCandidateDto> = {}): DuplicateCandidateDto {
  return {
    id: 'candidate-1',
    entityType: 'Company',
    displayName: 'Acme Ltda',
    matchReasons: [],
    createdAt: '2026-05-01T00:00:00Z',
    confidence: 'Low',
    recommendedAction: 'Proceed',
    ...overrides,
  };
}

describe('dedupe models helpers', () => {
  it('builds a readable title, falling back to the id', () => {
    expect(dedupeTitle(candidate())).toBe('Acme Ltda');
    expect(dedupeTitle(candidate({ displayName: '' }))).toBe('candidate-1');
    expect(dedupeTitle(null)).toBe('Registro');
  });

  it('translates the stable signal keys the API returns', () => {


    expect(dedupeSignalLabel('cnpj')).toBe('Mesmo CNPJ');
    expect(dedupeSignalLabel('name_tradeName')).toBe('Razão social bate com o nome fantasia');

    expect(dedupeSignalLabels(candidate({ matchReasons: ['cnpj', 'domain'] }))).toEqual([
      'Mesmo CNPJ',
      'Mesmo domínio',
    ]);
  });

  it('keeps an unknown signal visible instead of dropping it', () => {


    expect(dedupeSignalLabel('assinatura-de-email')).toBe('assinatura-de-email');
  });

  it('separates strong identity from coincidence, in words and in tone', () => {
    expect(dedupeConfidenceLabel('Exact')).toBe('Mesmo registro');
    expect(dedupeConfidenceLabel('Low')).toBe('Coincidência fraca');

    expect(dedupeConfidenceTone('Exact')).toBe('danger');
    expect(dedupeConfidenceTone('High')).toBe('warning');
    expect(dedupeConfidenceTone('Medium')).toBe('warning');
    expect(dedupeConfidenceTone('Low')).toBe('neutral');
  });

  it('only treats a Block recommendation as blocking', () => {


    expect(dedupeBlocks('Block')).toBe(true);
    expect(dedupeBlocks('Review')).toBe(false);
    expect(dedupeBlocks('Proceed')).toBe(false);
    expect(dedupeBlocks(undefined)).toBe(false);
  });

  it('routes to the record of each entity type', () => {
    expect(dedupeEntityRoute('Lead', 'abc')).toEqual(['/app/leads', 'abc']);
    expect(dedupeEntityRoute('Company', 'abc')).toEqual(['/app/companies', 'abc']);
    expect(dedupeEntityRoute('Contact', 'abc')).toEqual(['/app/contacts', 'abc']);
  });

  it('labels the entity types in Portuguese', () => {
    expect(dedupeEntityLabel('Contact')).toBe('contato');
    expect(dedupeEntityLabel('Company')).toBe('empresa');
  });
});
