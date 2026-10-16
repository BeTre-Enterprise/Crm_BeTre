import { ComponentFixture, TestBed } from '@angular/core/testing';

import { OpportunityStageStatusBadge } from '@features/admin-opportunity-stages/components/opportunity-stage-status-badge/opportunity-stage-status-badge';

describe('OpportunityStageStatusBadge', () => {
  let fixture: ComponentFixture<OpportunityStageStatusBadge>;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [OpportunityStageStatusBadge] });
    fixture = TestBed.createComponent(OpportunityStageStatusBadge);
  });

  it('should render active and inactive states', () => {
    fixture.componentRef.setInput('active', true);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Ativo');

    fixture.componentRef.setInput('active', false);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Inativo');
  });
});
