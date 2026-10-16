import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ActivityStatusBadge } from '@features/activities/components/activity-status-badge/activity-status-badge';

describe('ActivityStatusBadge', () => {
  let fixture: ComponentFixture<ActivityStatusBadge>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ActivityStatusBadge] }).compileComponents();
    fixture = TestBed.createComponent(ActivityStatusBadge);
  });

  it('should render overdue, today and done labels', () => {
    fixture.componentRef.setInput('activity', { status: 'Open', isOverdue: true });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Atrasada');

    fixture.componentRef.setInput('activity', { status: 'Open', isDueToday: true });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Hoje');

    fixture.componentRef.setInput('activity', { status: 'Done' });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Concluída');
  });
});
