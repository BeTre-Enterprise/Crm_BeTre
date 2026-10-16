import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { KanbanColumn } from '@features/opportunities/components/kanban-column/kanban-column';

describe('KanbanColumn', () => {
  let fixture: ComponentFixture<KanbanColumn>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [KanbanColumn],
      providers: [provideRouter([])],
    }).compileComponents();
    fixture = TestBed.createComponent(KanbanColumn);
  });

  it('should render column metrics and empty state', () => {
    fixture.componentRef.setInput('column', {
      stageId: 'stage-1',
      stageName: 'Discovery',
      sortOrder: 1,
      metrics: { count: 0, expectedValueTotal: 0, averageProbability: 0 },
      items: [],
    });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';



    expect(text).toContain('Discovery');
    expect(text).toContain('Sem oportunidades');
  });

  it('should emit the real stage id when the column is a virtual grouping', () => {
    fixture.componentRef.setInput('canMove', true);
    fixture.componentRef.setInput('column', {
      stageId: 'category-category-1',
      stageName: 'Analytics',
      sortOrder: 1,
      metrics: { count: 1, expectedValueTotal: 1000, averageProbability: 0.5 },
      items: [
        {
          id: 'opp-1',
          title: 'Projeto BI',
          stageId: 'stage-1',
          companyName: 'Cliente SA',
        },
      ],
    });
    const emitted = vi.fn();
    fixture.componentInstance.moveRequested.subscribe(emitted);
    fixture.detectChanges();

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.opp-card__move-btn')
      ?.click();

    expect(emitted).toHaveBeenCalledWith(expect.objectContaining({ currentStageId: 'stage-1' }));
  });
});
