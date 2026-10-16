import { ComponentFixture, TestBed } from '@angular/core/testing';

import { OpportunityStatusBadge } from '@features/opportunities/components/opportunity-status-badge/opportunity-status-badge';

describe('OpportunityStatusBadge', () => {
  let fixture: ComponentFixture<OpportunityStatusBadge>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [OpportunityStatusBadge] }).compileComponents();
    fixture = TestBed.createComponent(OpportunityStatusBadge);
  });

  it('should render opportunity status labels', () => {
    fixture.componentRef.setInput('status', 'Won');
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Ganha');
  });
});
