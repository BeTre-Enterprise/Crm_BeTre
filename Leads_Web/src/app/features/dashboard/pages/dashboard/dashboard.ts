import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type {
  ConversionAnalyticsDto,
  DimensionSliceDto,
  DurationDto,
  PipelineAnalyticsDto,
  RateDto,
  StageThroughputDto,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';

import { MetricCard, type MetricTone } from '../../components/metric-card/metric-card';
import { AnalyticsService, type CommercialAnalytics } from '../../services/analytics.service';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Meter } from '@shared/ui/meter/meter';
import { DateField } from '@shared/ui/forms/date-field/date-field';

type DashboardFilterForm = FormGroup<{
  from: FormControl<string>;
  to: FormControl<string>;
  ownerId: FormControl<string>;
}>;

/** Um bloco pequeno de coisa a fazer, com para onde ir. */
interface InsightItem {
  readonly label: string;
  readonly count: number;
  readonly detail: string;
  readonly route: string;
  readonly queryParams: Params;
}

/**
 * O Painel executivo: **como está a operação comercial?**
 *
 * <p>
 * Ele não repete a fila de `Minha operação` — essa responde "o que eu preciso fazer agora", e a
 * fronteira está em `docs/dashboard-boundary.md`. Aqui ficam poucos números escolhidos, o funil
 * com seus gargalos, e blocos curtos do que trava.
 * </p>
 * <p>
 * **Nada é calculado aqui.** Taxa, ciclo, ticket, ponderado e tempo por etapa vêm prontos da
 * API; esta tela formata. Uma segunda conta divergiria da primeira no primeiro caso de borda, e
 * a divergência só apareceria no fechamento do mês.
 * </p>
 * <p>
 * **Nulo não vira zero.** A API distingue "sem denominador" de "zero", e a tela preserva a
 * distinção: um cartão sem dado diz que não há dado, em vez de afirmar um resultado.
 * </p>
 */
@Component({
  selector: 'app-dashboard-page',
  imports: [DateField, EmptyState, ErrorState, FilterBar, LoadingState, Meter, MetricCard, OwnerSelect, PageHeader, ReactiveFormsModule, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class DashboardPage {
  private readonly analytics = inject(AnalyticsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  protected readonly filtersForm: DashboardFilterForm = new FormGroup({
    from: new FormControl('', { nonNullable: true }),
    to: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
  });

  protected readonly data = signal<CommercialAnalytics | null>(null);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');

  protected readonly firstName = computed(() => {
    const name = this.auth.user()?.name ?? '';
    return name.split(' ')[0] || (this.auth.user()?.email ?? '');
  });

  private readonly pipeline = computed<PipelineAnalyticsDto | null>(
    () => this.data()?.pipeline ?? null,
  );

  private readonly conversion = computed<ConversionAnalyticsDto | null>(
    () => this.data()?.conversion ?? null,
  );

  /**
   * Um funil sem nenhum negócio e sem nenhum fechamento não é um Painel vazio de erro: é uma
   * operação que ainda não começou, e a tela diz isso.
   */
  protected readonly isEmpty = computed(() => {
    const pipeline = this.pipeline();
    const conversion = this.conversion();
    if (!pipeline || !conversion) return false;

    return pipeline.openCount === 0 && conversion.wonCount === 0 && conversion.lostCount === 0;
  });

  protected readonly timeZoneId = computed(() => this.pipeline()?.timeZoneId ?? '');

  /**
   * Os quatro números do topo.
   *
   * Escolhidos, e não "todos os que a API devolve": o funil aberto e a previsão dizem onde a
   * operação está; a taxa de ganho e o ciclo dizem como ela se comporta. O resto é detalhe, e
   * detalhe fica atrás de um clique.
   */
  protected readonly headline = computed(() => {
    const pipeline = this.pipeline();
    const conversion = this.conversion();

    return [
      {
        label: 'Funil aberto',
        value: pipeline ? this.money(pipeline.openValue) : null,
        support: pipeline ? `${pipeline.openCount} negócios em aberto` : '',
        definition: 'Soma do valor esperado dos negócios com status aberto.',
        tone: 'default' as MetricTone,
        route: '/app/opportunities',
      },
      {
        label: 'Previsão ponderada',
        value: this.moneyOrNull(pipeline?.weightedPipeline),
        support:
          pipeline?.weightedPipeline == null
            ? 'Nenhum negócio aberto tem probabilidade estimada'
            : '',
        definition:
          'Valor de cada negócio vezes a probabilidade dele. Quem não tem probabilidade fica de fora — assumir 100% mostraria o funil bruto com outro nome.',
        tone: 'default' as MetricTone,
        route: '/app/opportunities',
      },
      {
        label: 'Taxa de ganho',
        value: this.percentOrNull(conversion?.winRate),
        support: this.rateSupport(conversion?.winRate, 'negócios fechados no período'),
        definition:
          'Ganhos sobre negócios fechados no período. Os que seguem abertos não entram na conta.',
        tone: this.winRateTone(conversion?.winRate),
        route: '/app/opportunities',
      },
      {
        label: 'Ciclo de venda',
        value: this.daysOrNull(conversion?.salesCycle?.medianDays),
        support: this.cycleSupport(conversion?.salesCycle),
        definition:
          'Mediana de dias entre criar e ganhar. Mediana, e não média: um negócio parado dois anos desloca a média de toda a equipe.',
        tone: 'default' as MetricTone,
        route: '/app/opportunities',
      },
    ];
  });

  /** O funil etapa a etapa, na ordem do processo. */
  protected readonly stages = computed<readonly StageThroughputDto[]>(
    () => this.pipeline()?.stages ?? [],
  );

  /**
   * A etapa onde os negócios mais demoram.
   *
   * Um gargalo só é gargalo com amostra: apontar a etapa mais lenta entre duas passagens
   * transformaria acaso em diagnóstico.
   */
  protected readonly bottleneck = computed<StageThroughputDto | null>(() => {
    const candidates = this.stages().filter(
      (stage) => (stage.timeInStage?.sampleSize ?? 0) >= 3 && stage.timeInStage?.medianDays != null,
    );

    if (candidates.length === 0) return null;

    return candidates.reduce((slowest, stage) =>
      (stage.timeInStage!.medianDays ?? 0) > (slowest.timeInStage!.medianDays ?? 0)
        ? stage
        : slowest,
    );
  });

  /** O que trava, em blocos curtos com destino. */
  protected readonly insights = computed<readonly InsightItem[]>(() => {
    const conversion = this.conversion();
    if (!conversion) return [];

    return [
      {
        label: 'Negócios sem próximo passo',
        count: conversion.stalledCount,
        detail: 'Abertos, sem nenhuma atividade futura marcada.',
        route: '/app/opportunities',
        queryParams: { status: 'Open' },
      },
      {
        label: 'Propostas aguardando retorno',
        count: conversion.proposalsPending,
        detail: 'Enviadas e dentro da validade.',
        route: '/app/proposals',
        queryParams: { status: 'Sent' },
      },
      {
        label: 'Propostas expiradas',
        count: conversion.proposalsExpired,
        detail: 'Passaram da validade sem decisão do cliente.',
        route: '/app/proposals',
        queryParams: { status: 'Sent' },
      },
    ].filter((item) => item.count > 0);
  });

  protected readonly bySource = computed<readonly DimensionSliceDto[]>(
    () => this.pipeline()?.bySource ?? [],
  );

  protected readonly byOwner = computed<readonly DimensionSliceDto[]>(
    () => this.pipeline()?.byOwner ?? [],
  );

  protected readonly lossReasons = computed<readonly DimensionSliceDto[]>(
    () => this.conversion()?.lossReasons ?? [],
  );

  protected readonly recurring = computed(() => {
    const pipeline = this.pipeline();
    if (!pipeline) return null;

    return {
      mrr: this.money(pipeline.mrr),
      arr: this.money(pipeline.arr),
      tcv: this.moneyOrNull(pipeline.tcv),
      indeterminate: pipeline.tcvIndeterminateCount,
    };
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const filters = {
        from: params.get('from') ?? '',
        to: params.get('to') ?? '',
        ownerId: params.get('ownerId') ?? '',
      };
      this.filtersForm.setValue(filters, { emitEvent: false });
      this.load(filters);
    });
  }

  protected applyFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: this.toQueryParams(this.filtersForm.getRawValue()),
    });
  }

  protected clearFilters(): void {
    this.filtersForm.reset({ from: '', to: '', ownerId: '' });
    void this.router.navigate([], { relativeTo: this.route, queryParams: {} });
  }

  protected stageShare(stage: StageThroughputDto): number {
    const total = this.stages().reduce((sum, item) => sum + item.openCount, 0);
    return total === 0 ? 0 : Math.round((stage.openCount / total) * 100);
  }

  protected stageTime(stage: StageThroughputDto): string {
    const duration = stage.timeInStage;
    if (!duration || duration.medianDays == null) return 'sem histórico';
    return `${this.formatDays(duration.medianDays)} (${duration.sampleSize} passagens)`;
  }

  protected money(value: number | null | undefined): string {
    return new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(
      value ?? 0,
    );
  }

  protected moneyOrNull(value: number | null | undefined): string | null {
    return value == null ? null : this.money(value);
  }

  protected percentOrNull(rate: RateDto | null | undefined): string | null {
    if (rate?.value == null) return null;
    return `${(rate.value * 100).toFixed(1).replace('.', ',')}%`;
  }

  protected countLabel(value: number): string {
    return new Intl.NumberFormat('pt-BR').format(value);
  }

  private daysOrNull(days: number | null | undefined): string | null {
    return days == null ? null : this.formatDays(days);
  }

  private formatDays(days: number): string {
    const rounded = Math.round(days);
    return `${rounded} ${rounded === 1 ? 'dia' : 'dias'}`;
  }

  /**
   * A frase que sustenta a taxa.
   *
   * "38%" não diz se são 3 de 8 ou 380 de 1000, e as duas leituras sustentam decisões
   * diferentes. Sem denominador, a frase explica a ausência em vez de sumir.
   */
  private rateSupport(rate: RateDto | null | undefined, unit: string): string {
    if (!rate) return '';
    if (rate.denominator === 0) return `Nenhum ${unit.replace(/s$/, '')} no período`;
    return `${rate.numerator} de ${rate.denominator} ${unit}`;
  }

  private cycleSupport(duration: DurationDto | null | undefined): string {
    if (!duration || duration.sampleSize === 0) return 'Nenhuma venda fechada no período';

    const average =
      duration.averageDays == null ? '' : ` · média ${this.formatDays(duration.averageDays)}`;
    return `${duration.sampleSize} vendas na amostra${average}`;
  }

  /**
   * O tom da taxa de ganho.
   *
   * Sem denominador não há tom: pintar de vermelho um mês sem fechamentos afirmaria uma queda
   * que ninguém mediu.
   */
  private winRateTone(rate: RateDto | null | undefined): MetricTone {
    if (rate?.value == null) return 'default';
    if (rate.value >= 0.5) return 'good';
    if (rate.value < 0.2) return 'attention';
    return 'default';
  }

  private toQueryParams(filters: { from: string; to: string; ownerId: string }): Params {
    return {
      from: filters.from || null,
      to: filters.to || null,
      ownerId: this.auth.can('users.read') ? filters.ownerId || null : null,
    };
  }

  private load(filters: { from: string; to: string; ownerId: string }): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.analytics
      .load(filters)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o dashboard agora.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.data.set(result));
  }
}
