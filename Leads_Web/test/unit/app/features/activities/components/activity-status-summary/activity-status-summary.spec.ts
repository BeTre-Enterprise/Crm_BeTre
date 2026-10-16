import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ActivityStatusSummary } from '@features/activities/components/activity-status-summary/activity-status-summary';

describe('ActivityStatusSummary', () => {
  let fixture: ComponentFixture<ActivityStatusSummary>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ActivityStatusSummary] }).compileComponents();
    fixture = TestBed.createComponent(ActivityStatusSummary);
  });

  it('renders summary counts', () => {
    fixture.componentRef.setInput('visibleCount', 4);
    fixture.componentRef.setInput('openCount', 3);
    fixture.componentRef.setInput('highPriorityCount', 2);
    fixture.componentRef.setInput('ownerCount', 1);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('4');
    expect(fixture.nativeElement.textContent).toContain('Alta prioridade');
  });
});
