import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';

import type { DuplicateCandidateDto, DuplicateCandidatesResponse } from '@core/api/generated';

import { DuplicateAlert } from '@shared/dedupe/components/duplicate-alert/duplicate-alert';

function candidate(overrides: Partial<DuplicateCandidateDto> = {}): DuplicateCandidateDto {
  return {
    id: 'company-2',
    entityType: 'Company',
    displayName: 'Cliente Ltda',
    matchReasons: ['cnpj'],
    createdAt: '2026-05-01T00:00:00Z',
    confidence: 'Exact',
    recommendedAction: 'Block',
    ...overrides,
  };
}

function response(
  overrides: Partial<DuplicateCandidatesResponse> = {},
): DuplicateCandidatesResponse {
  return {
    sourceId: '00000000-0000-0000-0000-000000000000',
    entityType: 'Company',
    candidates: [candidate()],
    recommendedAction: 'Block',
    ...overrides,
  };
}

async function setup(
  value: DuplicateCandidatesResponse | null,
): Promise<ComponentFixture<DuplicateAlert>> {
  await TestBed.configureTestingModule({
    imports: [DuplicateAlert],
    providers: [provideRouter([])],
  }).compileComponents();

  const fixture = TestBed.createComponent(DuplicateAlert);
  fixture.componentRef.setInput('entityType', 'Company');
  fixture.componentRef.setInput('result', value);
  fixture.detectChanges();
  return fixture;
}

describe('DuplicateAlert', () => {
  it('não aparece quando não há candidato', async () => {
    const fixture = await setup(response({ candidates: [], recommendedAction: 'Proceed' }));

    expect(fixture.nativeElement.querySelector('.duplicate-alert')).toBeNull();
  });



  it('bloqueia identidade forte em vez de pedir uma decisão', async () => {
    const fixture = await setup(response());

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('já existe');
    expect(text).toContain('Mesmo CNPJ');
    expect(fixture.nativeElement.querySelector('.duplicate-alert--blocked')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('button')).toBeNull();
  });

  it('deixa a pessoa seguir quando a coincidência é apenas provável', async () => {
    const acknowledged = vi.fn();
    const fixture = await setup(
      response({
        candidates: [
          candidate({ confidence: 'Medium', recommendedAction: 'Review', matchReasons: ['name'] }),
        ],
        recommendedAction: 'Review',
      }),
    );
    fixture.componentInstance.acknowledged.subscribe(acknowledged);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Pode ser');
    fixture.nativeElement.querySelector('button').click();

    expect(acknowledged).toHaveBeenCalledWith(expect.objectContaining({ id: 'company-2' }));
  });



  it('abre o candidato sem descartar o formulário em andamento', async () => {
    const fixture = await setup(response());

    const link = fixture.nativeElement.querySelector('a');
    expect(link.getAttribute('target')).toBe('_blank');
    expect(link.getAttribute('href')).toContain('/app/companies/company-2');
  });
});
