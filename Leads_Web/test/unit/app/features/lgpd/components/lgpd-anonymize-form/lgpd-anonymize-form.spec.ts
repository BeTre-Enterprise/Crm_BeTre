import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { LgpdAnonymizeForm } from '@features/lgpd/components/lgpd-anonymize-form/lgpd-anonymize-form';

describe('LgpdAnonymizeForm', () => {
  let fixture: ComponentFixture<LgpdAnonymizeForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LgpdAnonymizeForm],
    }).compileComponents();

    fixture = TestBed.createComponent(LgpdAnonymizeForm);
    fixture.detectChanges();
  });

  it('requires reason and strong confirmation', () => {
    const submitted = vi.fn();
    fixture.componentInstance.submitted.subscribe(submitted);

    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));

    expect(submitted).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('motivo');
    expect(fixture.nativeElement.textContent).toContain('ANONIMIZAR');
  });

  it('emits anonymization payload when confirmation is valid', () => {
    const submitted = vi.fn();
    fixture.componentInstance.submitted.subscribe(submitted);

    fixture.componentInstance['form'].patchValue({
      email: 'titular@empresa.com',
      reason: 'Solicitacao formal do titular',
      leads: true,
      contacts: false,
      activities: true,
      acknowledged: true,
      confirmation: 'ANONIMIZAR',
    });
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));

    expect(submitted).toHaveBeenCalledWith(
      expect.objectContaining({
        email: 'titular@empresa.com',
        reason: 'Solicitacao formal do titular',
        scope: expect.objectContaining({ leads: true, contacts: false, activities: true }),
      }),
    );
  });
});
