import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';

import type { DuplicateCandidateDto } from '@core/api/generated';

import { DuplicateCandidatesList } from '@shared/dedupe/components/duplicate-candidates-list/duplicate-candidates-list';

function candidate(overrides: Partial<DuplicateCandidateDto> = {}): DuplicateCandidateDto {
  return {
    id: '2',
    entityType: 'Contact',
    displayName: 'Duplicado',
    matchReasons: ['email_company'],
    createdAt: '2026-05-01T00:00:00Z',
    confidence: 'Medium',
    recommendedAction: 'Review',
    ...overrides,
  };
}

describe('DuplicateCandidatesList', () => {
  async function setup(): Promise<ComponentFixture<DuplicateCandidatesList>> {
    await TestBed.configureTestingModule({
      imports: [DuplicateCandidatesList],
      providers: [provideRouter([])],
    }).compileComponents();
    const fixture = TestBed.createComponent(DuplicateCandidatesList);
    fixture.componentRef.setInput('entityType', 'Contact');
    return fixture;
  }

  it('renders empty state when there are no candidates', async () => {
    const fixture = await setup();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sem duplicados');
  });

  it('emits merge when allowed', async () => {
    const fixture = await setup();
    const handler = vi.fn();
    fixture.componentRef.setInput('canMerge', true);
    fixture.componentRef.setInput('candidates', [candidate()]);
    fixture.componentInstance.mergeRequested.subscribe(handler);
    fixture.detectChanges();

    fixture.nativeElement.querySelector('button').click();

    expect(handler).toHaveBeenCalledWith(expect.objectContaining({ id: '2' }));
  });



  it('traduz os sinais e a confiança para quem precisa decidir', async () => {
    const fixture = await setup();
    fixture.componentRef.setInput('candidates', [candidate()]);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Mesmo e-mail nesta empresa');
    expect(text).toContain('Provável duplicado');
    expect(text).not.toContain('email_company');
  });

  it('does not render merge action for read-only users', async () => {
    const fixture = await setup();
    fixture.componentRef.setInput('canMerge', false);
    fixture.componentRef.setInput('candidates', [candidate()]);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('button')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Perfil de leitura');
  });
});
