import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import type { ConversionAnalyticsDto, PipelineAnalyticsDto } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

import { AnalyticsService } from '@features/dashboard/services/analytics.service';
import { DashboardPage } from '@features/dashboard/pages/dashboard/dashboard';

function pipeline(partial: Partial<PipelineAnalyticsDto> = {}): PipelineAnalyticsDto {
  return {
    generatedAtUtc: '2026-05-06T12:00:00Z',
    timeZoneId: 'America/Sao_Paulo',
    openCount: 7,
    openValue: 250_000,
    weightedPipeline: 90_000,
    averageTicket: 35_000,
    mrr: 4_000,
    arr: 48_000,
    tcv: 180_000,
    tcvIndeterminateCount: 2,
    stages: [
      {
        stageId: 'stage-1',
        stageName: 'Prospecção',
        sortOrder: 1,
        openCount: 5,
        openValue: 150_000,
        enteredInPeriod: 9,
        advancedInPeriod: 4,
        advanceRate: { value: 0.4444, numerator: 4, denominator: 9 },
        timeInStage: { averageDays: 12, medianDays: 9, sampleSize: 8 },
      },
      {
        stageId: 'stage-2',
        stageName: 'Proposta',
        sortOrder: 2,
        openCount: 2,
        openValue: 100_000,
        enteredInPeriod: 4,
        advancedInPeriod: 1,
        advanceRate: { value: 0.25, numerator: 1, denominator: 4 },
        timeInStage: { averageDays: 41, medianDays: 38, sampleSize: 4 },
      },
    ],
    bySource: [{ id: 'src-1', label: 'Indicação', count: 4, value: 120_000 }],
    byOwner: [{ id: 'user-1', label: 'Maria Comercial', count: 7, value: 250_000 }],
    byCategory: [],
    ...partial,
  };
}

function conversion(partial: Partial<ConversionAnalyticsDto> = {}): ConversionAnalyticsDto {
  return {
    generatedAtUtc: '2026-05-06T12:00:00Z',
    timeZoneId: 'America/Sao_Paulo',
    wonCount: 3,
    lostCount: 5,
    wonValue: 105_000,
    winRate: { value: 0.375, numerator: 3, denominator: 8 },
    lossRate: { value: 0.625, numerator: 5, denominator: 8 },
    leadConversion: { value: 0.2, numerator: 2, denominator: 10 },
    salesCycle: { averageDays: 47.5, medianDays: 31, sampleSize: 3 },
    lossReasons: [{ id: 'reason-1', label: 'Preço', count: 3, value: 0 }],
    disqualificationReasons: [],
    stalledCount: 4,
    proposalsPending: 2,
    proposalsExpired: 1,
    ...partial,
  };
}

describe('DashboardPage', () => {
  let fixture: ComponentFixture<DashboardPage>;
  let analytics: { load: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let router: Router;

  function setup(
    data: { pipeline: PipelineAnalyticsDto; conversion: ConversionAnalyticsDto } | null = {
      pipeline: pipeline(),
      conversion: conversion(),
    },
  ) {
    analytics = { load: vi.fn().mockReturnValue(of(data)) };
    queryParams = new BehaviorSubject(convertToParamMap({}));

    TestBed.configureTestingModule({
      imports: [DashboardPage],
      providers: [
        provideRouter([]),
        { provide: AnalyticsService, useValue: analytics },
        { provide: AuthService, useValue: authStub({ capabilities: FULL_ACCESS }) },
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () =>
              of([{ id: 'user-1', label: 'Maria Comercial', email: 'maria@betre.local' }]),
          },
        },
        { provide: ActivatedRoute, useValue: { queryParamMap: queryParams } },
      ],
    });

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(DashboardPage);
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  afterEach(() => TestBed.resetTestingModule());

  it('shows the four chosen numbers, not every metric available', () => {
    setup();

    const cards = (fixture.nativeElement as HTMLElement).querySelectorAll('app-metric-card');

    expect(cards).toHaveLength(4);
    expect(text()).toContain('Funil aberto');
    expect(text()).toContain('Previsão ponderada');
    expect(text()).toContain('Taxa de ganho');
    expect(text()).toContain('Ciclo de venda');
  });

  it('shows what sustains each number', () => {


    setup();

    expect(text()).toContain('37,5%');
    expect(text()).toContain('3 de 8 negócios fechados no período');
    expect(text()).toContain('3 vendas na amostra');
  });

  it('says there is no data instead of showing zero', () => {


    setup({
      pipeline: pipeline({ weightedPipeline: null }),
      conversion: conversion({
        winRate: { value: null, numerator: 0, denominator: 0 },
        salesCycle: { averageDays: null, medianDays: null, sampleSize: 0 },
      }),
    });

    expect(text()).toContain('Sem dados no período');
    expect(text()).toContain('Nenhum negócio aberto tem probabilidade estimada');
    expect(text()).toContain('Nenhuma venda fechada no período');
    expect(text()).not.toContain('0,0%');
  });

  it('never paints a month without closings as a bad month', () => {

    setup({
      pipeline: pipeline(),
      conversion: conversion({ winRate: { value: null, numerator: 0, denominator: 0 } }),
    });

    const tones = [...(fixture.nativeElement as HTMLElement).querySelectorAll('[data-tone]')].map(
      (element) => element.getAttribute('data-tone'),
    );

    expect(tones).not.toContain('bad');
    expect(tones).not.toContain('attention');
  });

  it('does not repeat the task queue of Minha operação', () => {


    setup();

    expect(text()).toContain('Minha operação');
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('a[href="/app/my-work"]'),
    ).not.toBeNull();


    expect(text()).not.toContain('Atividades atrasadas');
    expect(text()).not.toContain('Agenda do dia');
  });

  it('points at the bottleneck only when the sample sustains it', () => {
    setup();
    expect(text()).toContain('Onde os negócios mais demoram');
    expect(text()).toContain('Proposta');



    TestBed.resetTestingModule();
    setup({
      pipeline: pipeline({
        stages: [
          {
            stageId: 'stage-1',
            stageName: 'Prospecção',
            sortOrder: 1,
            openCount: 1,
            openValue: 1000,
            enteredInPeriod: 2,
            advancedInPeriod: 1,
            advanceRate: { value: 0.5, numerator: 1, denominator: 2 },
            timeInStage: { averageDays: 90, medianDays: 90, sampleSize: 2 },
          },
        ],
      }),
      conversion: conversion(),
    });

    expect(text()).not.toContain('Onde os negócios mais demoram');
  });

  it('keeps the analytic detail one click away instead of on the first screen', () => {
    setup();

    const details = (fixture.nativeElement as HTMLElement).querySelector('details');

    expect(details).not.toBeNull();
    expect(details?.hasAttribute('open')).toBe(false);
    expect(text()).toContain('Motivos de perda');
  });

  it('explains the deals left out of TCV instead of hiding them', () => {
    setup();

    expect(text()).toContain('negócio(s) com prazo indeterminado');
  });

  it('declares the time zone the period was read in', () => {
    setup();

    expect(text()).toContain('America/Sao_Paulo');
  });

  it('asks the server for the filters, and does not filter in the browser', () => {
    setup();

    fixture.componentInstance['filtersForm'].setValue({
      from: '2026-05-01',
      to: '2026-05-31',
      ownerId: 'user-1',
    });
    (fixture.componentInstance as unknown as { applyFilters(): void }).applyFilters();

    expect(router.navigate).toHaveBeenCalledWith([], {
      relativeTo: TestBed.inject(ActivatedRoute),
      queryParams: { from: '2026-05-01', to: '2026-05-31', ownerId: 'user-1' },
    });

    queryParams.next(convertToParamMap({ from: '2026-05-01', ownerId: 'user-1' }));
    fixture.detectChanges();

    expect(analytics.load).toHaveBeenLastCalledWith({
      from: '2026-05-01',
      to: '',
      ownerId: 'user-1',
    });
  });

  it('says the funnel is empty instead of drawing an empty chart', () => {
    setup({
      pipeline: pipeline({ openCount: 0, openValue: 0, stages: [], bySource: [], byOwner: [] }),
      conversion: conversion({
        wonCount: 0,
        lostCount: 0,
        stalledCount: 0,
        proposalsPending: 0,
        proposalsExpired: 0,
      }),
    });

    expect(text()).toContain('Nenhum negócio no recorte');
  });

  it('shows an error state when the metrics cannot be loaded', () => {
    analytics = { load: vi.fn().mockReturnValue(throwError(() => new Error('api'))) };
    queryParams = new BehaviorSubject(convertToParamMap({}));

    TestBed.configureTestingModule({
      imports: [DashboardPage],
      providers: [
        provideRouter([]),
        { provide: AnalyticsService, useValue: analytics },
        { provide: AuthService, useValue: authStub({ capabilities: FULL_ACCESS }) },
        { provide: UsersLookupService, useValue: { getOwnerOptions: () => of([]) } },
        { provide: ActivatedRoute, useValue: { queryParamMap: queryParams } },
      ],
    });

    fixture = TestBed.createComponent(DashboardPage);
    fixture.detectChanges();

    expect(text()).toContain('Não foi possível carregar o dashboard agora.');
  });
});
