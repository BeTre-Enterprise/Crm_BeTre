import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RateCardStatusBadge } from '@features/rate-card/components/rate-card-status-badge/rate-card-status-badge';

describe('RateCardStatusBadge', () => {
  let fixture: ComponentFixture<RateCardStatusBadge>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [RateCardStatusBadge] }).compileComponents();
    fixture = TestBed.createComponent(RateCardStatusBadge);
  });

  it('renders current status', () => {
    fixture.componentRef.setInput('status', 'current');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Vigente');
  });

  it('renders expired status', () => {
    fixture.componentRef.setInput('status', 'expired');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Expirado');
  });
});
