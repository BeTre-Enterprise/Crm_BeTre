import { ComponentFixture, TestBed } from '@angular/core/testing';

import { StageHistory, type StageHistoryEntry } from '@features/opportunities/components/stage-history/stage-history';

describe('StageHistory', () => {
  let fixture: ComponentFixture<StageHistory>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [StageHistory] }).compileComponents();
    fixture = TestBed.createComponent(StageHistory);
  });

  function rows(): string[] {
    return Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('li')).map(
      (row) => row.textContent ?? '',
    );
  }

  it('should render stage history sorted by most recent change first', () => {
    const items: StageHistoryEntry[] = [
      {
        id: 'old',
        changedAt: '2026-05-01T10:00:00Z',
        fromStageName: 'Lead',
        toStageId: 'stage-2',
        toStageName: 'Discovery',
        daysInStage: 2,
        actorLabel: 'Maria Comercial',
      },
      {
        id: 'new',
        changedAt: '2026-05-03T10:00:00Z',
        fromStageName: 'Discovery',
        toStageId: 'stage-3',
        toStageName: 'Proposal',
        reason: 'Cliente pediu proposta',
        daysInStage: 11,
        actorLabel: 'Maria Comercial',
      },
    ];
    fixture.componentRef.setInput('items', items);
    fixture.detectChanges();

    expect(rows()[0]).toContain('Proposal');
    expect(rows()[0]).toContain('Cliente pediu proposta');
    expect(rows()[1]).toContain('Discovery');
  });


  it('should say how long the deal sat on each stage', () => {
    fixture.componentRef.setInput('items', [
      {
        id: 'a',
        changedAt: '2026-05-03T10:00:00Z',
        toStageId: 'stage-3',
        toStageName: 'Proposal',
        daysInStage: 11,
        actorLabel: 'Sistema',
      },
      {
        id: 'b',
        changedAt: '2026-05-01T10:00:00Z',
        toStageId: 'stage-1',
        toStageName: 'Lead',
        daysInStage: 0,
        actorLabel: 'Sistema',
      },
    ] satisfies StageHistoryEntry[]);
    fixture.detectChanges();

    expect(rows()[0]).toContain('11 dias nesta etapa');
    expect(rows()[1]).toContain('Menos de um dia nesta etapa');
  });
});
