import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { RateCardService } from '@features/rate-card/services/rate-card.service';
import { RateCardForm } from '@features/rate-card/components/rate-card-form/rate-card-form';

describe('RateCardForm', () => {
  let fixture: ComponentFixture<RateCardForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RateCardForm],
      providers: [
        {
          provide: RateCardService,
          useValue: { searchLaborRoles: vi.fn().mockReturnValue(of({ items: [], total: 0 })) },
        },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(RateCardForm);
    fixture.detectChanges();
  });

  it('emits rate payload on submit', () => {
    const spy = vi.spyOn(fixture.componentInstance.submitted, 'emit');
    fixture.componentInstance['form'].patchValue({
      laborRoleId: 'role-1',
      hourlyRate: 180.5,
      currency: 'brl',
      validFrom: '2026-05-01',
      validTo: '2026-12-31',
      notes: ' Rate comercial ',
    });

    fixture.componentInstance['submit']();

    expect(spy).toHaveBeenCalledWith({
      laborRoleId: 'role-1',
      hourlyRate: 180.5,
      currency: 'BRL',
      validFrom: '2026-05-01',
      validTo: '2026-12-31',
      notes: 'Rate comercial',
    });
  });

  it('blocks invalid period', () => {
    fixture.componentInstance['form'].patchValue({
      laborRoleId: 'role-1',
      hourlyRate: 100,
      currency: 'BRL',
      validFrom: '2026-06-01',
      validTo: '2026-05-01',
    });

    expect(fixture.componentInstance['invalidPeriod']()).toBe(true);
  });
});
