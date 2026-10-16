import type { Capability } from '@core/api/generated';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { signal } from '@angular/core';

import { AuthService } from '@core/auth/auth.service';
import { ViewportService } from '@core/layout/viewport.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { OpportunitiesBoardPage } from '@features/opportunities/pages/opportunities-board/opportunities-board';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('OpportunitiesBoardPage', () => {
  let fixture: ComponentFixture<OpportunitiesBoardPage>;
  let service: Record<string, ReturnType<typeof vi.fn>>;
  let toast: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  const card = {
    id: 'opp-1',
    title: 'Projeto BI',
    stageId: 'stage-1',
    companyName: 'Cliente SA',
    categoryId: 'category-1',
    categoryName: 'Analytics',
    expectedValue: 12000,
    probability: 0.6,
    expectedCloseDate: '2026-05-20T00:00:00Z',
    ownerName: 'Maria Comercial',
    ownerUserId: 'owner-1',
    status: 'Open',
    daysInStage: 42,
    isStalled: true,
    hasNoNextStep: true,
  } as const;

  const board = {
    columns: [
      {
        stageId: 'stage-1',
        stageName: 'Discovery',
        sortOrder: 1,
        totalCount: 137,
        metrics: {
          count: 137,
          expectedValueTotal: 12000,
          averageProbability: 0.6,
          weightedValueTotal: 7200,
          mrrTotal: 3000,
          arrTotal: 36000,
          tcvTotal: 36000,
          indeterminateTcvCount: 0,
          stalledCount: 1,
          withoutNextStepCount: 1,
        },
        items: [card],
      },
      {
        stageId: 'stage-2',
        stageName: 'Proposal',
        sortOrder: 2,
        totalCount: 0,
        metrics: {
          count: 0,
          expectedValueTotal: 0,
          averageProbability: 0,
          weightedValueTotal: 0,
          mrrTotal: 0,
          arrTotal: 0,
          tcvTotal: 0,
          indeterminateTcvCount: 0,
          stalledCount: 0,
          withoutNextStepCount: 0,
        },
        items: [],
      },
    ],
    summary: {
      totalCount: 137,
      expectedValueTotal: 12000,
      weightedValueTotal: 7200,
      mrrTotal: 3000,
      arrTotal: 36000,
      tcvTotal: 36000,
      indeterminateTcvCount: 0,
      stalledCount: 1,
      withoutNextStepCount: 1,
      byOwner: [],
      byCategory: [],
    },
  } as const;

  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let compact: ReturnType<typeof signal<boolean>>;
  let router: Router;

  async function setup(
    capabilities: readonly Capability[] = FULL_ACCESS,
    isCompact = false,
  ): Promise<void> {
    service = {
      board: vi.fn().mockReturnValue(of(board)),
      moveStage: vi.fn().mockReturnValue(of({ id: 'opp-1', stageId: 'stage-2' })),
      categories: vi.fn().mockReturnValue(of([{ id: 'category-1', name: 'Analytics' }])),
      stages: vi.fn().mockReturnValue(
        of([
          { id: 'stage-1', name: 'Discovery', sortOrder: 1, isActive: true },
          { id: 'stage-2', name: 'Proposal', sortOrder: 2, isActive: true },
        ]),
      ),
    };
    toast = { success: vi.fn(), error: vi.fn() };
    queryParams = new BehaviorSubject(convertToParamMap({}));
    compact = signal(isCompact);

    await TestBed.configureTestingModule({
      imports: [OpportunitiesBoardPage],
      providers: [
        provideRouter([{ path: '**', children: [] }]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({}) }, queryParamMap: queryParams },
        },
        { provide: ViewportService, useValue: { isCompact: compact.asReadonly() } },
        { provide: AuthService, useValue: authStub({ capabilities, user: { id: 'owner-1' } }) },
        { provide: OpportunitiesService, useValue: service },
        { provide: ToastService, useValue: toast },
        {
          provide: UsersLookupService,
          useValue: { getOwnerOptions: () => of([{ id: 'owner-1', label: 'Maria Comercial' }]) },
        },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(OpportunitiesBoardPage);
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  function component<T>(): T {
    return fixture.componentInstance as unknown as T;
  }

  afterEach(() => TestBed.resetTestingModule());

  it('should render board columns, cards and server-side totals', async () => {
    await setup();

    expect(text()).toContain('Discovery');
    expect(text()).toContain('Projeto BI');
    expect(text()).toContain('Cliente SA');
    expect(service['board']).toHaveBeenCalled();
  });



  it('mostra o total da etapa, e não o número de cartões carregados', async () => {
    await setup();

    expect(text()).toContain('137');
    expect(text()).toContain('+ 136 nesta etapa');
  });


  it('manda todo filtro para o servidor', async () => {
    await setup();

    component<{ toggleMine(): void }>().toggleMine();
    expect(service['board']).toHaveBeenLastCalledWith(expect.objectContaining({ mine: true }));

    component<{ toggleStalled(): void }>().toggleStalled();
    expect(service['board']).toHaveBeenLastCalledWith(expect.objectContaining({ stalled: true }));

    component<{ selectOwner(id: string | null): void }>().selectOwner('owner-1');
    expect(service['board']).toHaveBeenLastCalledWith(
      expect.objectContaining({ ownerId: 'owner-1' }),
    );

    component<{ setDateRange(range: string): void }>().setDateRange('overdue');
    expect(service['board']).toHaveBeenLastCalledWith(
      expect.objectContaining({ closeDateOverdue: true }),
    );
  });


  it('arrastar e o menu Mover disparam o mesmo comando', async () => {
    await setup();

    component<{ onDropped(event: { opportunityId: string; stageId: string }): void }>().onDropped({
      opportunityId: 'opp-1',
      stageId: 'stage-2',
    });

    expect(service['moveStage']).toHaveBeenLastCalledWith('opp-1', {
      stageId: 'stage-2',
      reason: null,
    });

    component<{ openMove(event: unknown): void }>().openMove({
      item: card,
      currentStageId: 'stage-1',
    });
    component<{ moveStage(event: { stageId: string; reason: string | null }): void }>().moveStage({
      stageId: 'stage-2',
      reason: 'Avancou proposta',
    });

    expect(service['moveStage']).toHaveBeenLastCalledWith('opp-1', {
      stageId: 'stage-2',
      reason: 'Avancou proposta',
    });
  });

  it('move otimista e recarrega o board depois do sucesso', async () => {
    await setup();

    component<{ onDropped(event: { opportunityId: string; stageId: string }): void }>().onDropped({
      opportunityId: 'opp-1',
      stageId: 'stage-2',
    });

    expect(toast.success).toHaveBeenCalled();



    expect(service['board']).toHaveBeenCalledTimes(2);
  });


  it('desfaz o movimento quando o servidor recusa', async () => {
    await setup();
    service['moveStage'].mockReturnValueOnce(throwError(() => new Error('invalid transition')));

    component<{ onDropped(event: { opportunityId: string; stageId: string }): void }>().onDropped({
      opportunityId: 'opp-1',
      stageId: 'stage-2',
    });
    fixture.detectChanges();

    expect(toast.error).toHaveBeenCalledWith(
      'Não foi possível mover',
      'Revise a transição ou tente novamente.',
    );

    const columns = component<{ columns(): { stageId: string; items: unknown[] }[] }>().columns();
    expect(columns.find((column) => column.stageId === 'stage-1')?.items).toHaveLength(1);
    expect(columns.find((column) => column.stageId === 'stage-2')?.items).toHaveLength(0);
  });



  it('em conflito, recarrega o board e explica', async () => {
    await setup();
    service['moveStage'].mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 409, statusText: 'Conflict' })),
    );

    component<{ onDropped(event: { opportunityId: string; stageId: string }): void }>().onDropped({
      opportunityId: 'opp-1',
      stageId: 'stage-2',
    });

    expect(toast.error).toHaveBeenCalledWith(
      'Alguém moveu antes',
      'Esta oportunidade mudou enquanto você trabalhava. Recarregamos o board com o estado atual.',
    );
    expect(service['board']).toHaveBeenCalledTimes(2);
  });


  it('anuncia negócio parado e sem próxima ação em texto', async () => {
    await setup();

    expect(text()).toContain('Parado há 42d');
    expect(text()).toContain('Sem próxima ação');
  });



  it('troca para a visão por etapa em tela estreita, sem buscar de novo', async () => {
    await setup(FULL_ACCESS, true);

    expect(text()).toContain('Discovery');
    expect(text()).toContain('Nesta etapa');


    expect(service['board']).toHaveBeenCalledTimes(1);
  });

  it('guarda a etapa escolhida na URL', async () => {
    await setup(FULL_ACCESS, true);

    component<{ selectStage(stageId: string): void }>().selectStage('stage-2');

    expect(router.navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({ queryParams: { stage: 'stage-2' } }),
    );

    queryParams.next(convertToParamMap({ stage: 'stage-2' }));
    fixture.detectChanges();

    expect(
      component<{ selectedColumn(): { stageId: string } | null }>().selectedColumn()?.stageId,
    ).toBe('stage-2');
  });

  it('should not allow Leitura to start a move', async () => {
    await setup(['opportunities.read']);

    component<{ openMove(event: unknown): void }>().openMove({
      item: { id: 'opp-1' },
      currentStageId: 'stage-1',
    });

    expect(component<{ selected(): unknown }>().selected()).toBeNull();
  });
});
