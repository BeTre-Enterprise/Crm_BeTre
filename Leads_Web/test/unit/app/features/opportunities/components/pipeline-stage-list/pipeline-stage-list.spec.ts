import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import type { OpportunityBoardColumnDto } from '@features/opportunities/models/opportunities.models';
import { PipelineStageList } from '@features/opportunities/components/pipeline-stage-list/pipeline-stage-list';

describe('PipelineStageList', () => {
  let fixture: ComponentFixture<PipelineStageList>;

  const discovery: OpportunityBoardColumnDto = {
    stageId: 'stage-1',
    stageName: 'Discovery',
    sortOrder: 1,
    totalCount: 137,
    metrics: {
      count: 137,
      expectedValueTotal: 12000,
      weightedValueTotal: 7200,
      stalledCount: 3,
    },
    items: [
      {
        id: 'opp-1',
        title: 'Projeto BI',
        stageId: 'stage-1',
        companyName: 'Cliente SA',
        expectedValue: 12000,
        probability: 0.6,
        ownerName: 'Maria Comercial',
        daysInStage: 42,
        isStalled: true,
      },
    ],
  } as OpportunityBoardColumnDto;

  const proposal: OpportunityBoardColumnDto = {
    stageId: 'stage-2',
    stageName: 'Proposal',
    sortOrder: 2,
    totalCount: 0,
    metrics: { count: 0, expectedValueTotal: 0, weightedValueTotal: 0, stalledCount: 0 },
    items: [],
  } as OpportunityBoardColumnDto;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PipelineStageList],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(PipelineStageList);
    fixture.componentRef.setInput('columns', [discovery, proposal]);
    fixture.componentRef.setInput('selectedColumn', discovery);
    fixture.componentRef.setInput('canMove', true);
    fixture.detectChanges();
  });

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  it('should offer every stage as a one-tap target', () => {
    const tabs = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('[role="tab"]'),
    );

    expect(tabs).toHaveLength(2);
    expect(tabs[0].getAttribute('aria-selected')).toBe('true');
    expect(tabs[1].getAttribute('aria-selected')).toBe('false');
    expect(text()).toContain('Discovery');
    expect(text()).toContain('Proposal');
  });

  it('should emit the chosen stage instead of scrolling to it', () => {
    const selected: string[] = [];
    fixture.componentInstance.stageSelected.subscribe((stageId) => selected.push(stageId));

    const tabs = (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>(
      '[role="tab"]',
    );
    tabs[1].click();

    expect(selected).toEqual(['stage-2']);
  });


  it('should keep the stage numbers visible', () => {
    expect(text()).toContain('137');
    expect(text()).toContain('Ponderado');
    expect(text()).toContain('Parados');
  });

  it('should keep aging, owner and value readable on the card', () => {
    expect(text()).toContain('Projeto BI');
    expect(text()).toContain('Cliente SA');
    expect(text()).toContain('Parado há 42d');
  });


  it('should move through a button, not a drag', () => {
    const moves: { currentStageId: string | null }[] = [];
    fixture.componentInstance.moveRequested.subscribe((event) => moves.push(event));

    const moveButton = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('button'),
    ).find((button) => button.textContent?.trim() === 'Mover');

    moveButton?.click();

    expect(moves).toHaveLength(1);
    expect(moves[0].currentStageId).toBe('stage-1');
  });

  it('should say what the column limit left out', () => {
    expect(text()).toContain('+ 136 nesta etapa');
  });

  it('should explain an empty stage instead of showing nothing', () => {
    fixture.componentRef.setInput('selectedColumn', proposal);
    fixture.detectChanges();

    expect(text()).toContain('Sem oportunidades');
  });
});
