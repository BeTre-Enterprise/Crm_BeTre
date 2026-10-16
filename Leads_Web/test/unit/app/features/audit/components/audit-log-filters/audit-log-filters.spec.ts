import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { AuditLogFiltersComponent } from '@features/audit/components/audit-log-filters/audit-log-filters';

describe('AuditLogFiltersComponent', () => {
  let fixture: ComponentFixture<AuditLogFiltersComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AuditLogFiltersComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(AuditLogFiltersComponent);
    fixture.detectChanges();
  });

  it('emits filter values', () => {
    const submitted = vi.fn();
    fixture.componentInstance.submitted.subscribe(submitted);

    fixture.componentInstance['form'].patchValue({
      entityType: 'Company',
      action: 'Updated',
    });
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));

    expect(submitted).toHaveBeenCalledWith(
      expect.objectContaining({ entityType: 'Company', action: 'Updated' }),
    );
  });

  it('emits clear action', () => {
    const cleared = vi.fn();
    fixture.componentInstance.cleared.subscribe(cleared);




    fixture.nativeElement.querySelector('button[aria-label="Limpar filtros"]').click();

    expect(cleared).toHaveBeenCalled();
  });
});
