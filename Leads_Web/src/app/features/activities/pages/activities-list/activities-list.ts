import { Component, DestroyRef, inject, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ViewportService } from '@core/layout/viewport.service';
import { UserPreferencesService } from '@core/preferences/user-preferences.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { ConfirmDialog, type ConfirmDecision } from '@shared/ui/dialogs/confirm-dialog';
import { DataTableShell, type DataTableSort } from '@shared/ui/data-table-shell/data-table-shell';
import { EntityAvatar } from '@shared/ui/entity-avatar/entity-avatar';
import { EntityTabs, type EntityTabItem } from '@shared/ui/entity-tabs/entity-tabs';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { StatusPill, type StatusPillTone } from '@shared/ui/status-pill/status-pill';

import { ActivityStatusSummary } from '../../components/activity-status-summary/activity-status-summary';
import type {
  ActivityDto,
  ActivityFilters,
  ActivityOutcome,
  ActivityPriority,
  ActivityScope,
  ActivityStatus,
  ActivityType,
  ActivityView,
} from '../../models/activities.models';
import {
  ACTIVITY_OUTCOME_OPTIONS,
  ACTIVITY_PRIORITY_OPTIONS,
  ACTIVITY_SORT_COLUMNS,
  ACTIVITY_STATUS_OPTIONS,
  ACTIVITY_TYPE_OPTIONS,
  ACTIVITY_VIEW_OPTIONS,
  type ActivitySortColumn,
} from '../../models/activities.models';
import { ActivitiesService } from '../../services/activities.service';
import { ActivityRefreshService } from '../../services/activity-refresh.service';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import {
  activityDate,
  addDays,
  dateParam,
  isActivityOpen,
  isActivityOverdue,
  isHighPriorityActivity,
  parseDateParam,
  weekDays,
  weekRangeLabel,
  weekStartFor,
} from '../../utils/activity-date.utils';
import {
  shiftMonth,
  todayDateParam,
  zonedDateKey,
  zonedDateLabel,
  zonedDateRangeUtc,
  zonedHour,
  zonedInputToUtc,
  zonedTimeLabel,
} from '../../utils/activity-time-zone.utils';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';
import { DateField } from '@shared/ui/forms/date-field/date-field';

type ActivityFilterForm = FormGroup<{
  type: FormControl<string>;
  status: FormControl<string>;
  priority: FormControl<string>;
  ownerId: FormControl<string>;
  from: FormControl<string>;
  to: FormControl<string>;
}>;

/**
 * As visões que recortam sozinhas, sem depender de datas digitadas.
 *
 * O servidor resolve "hoje" no fuso de quem pergunta. Calcular aqui faria a agenda de quem
 * trabalha às 22h em São Paulo já mostrar as atividades de amanhã.
 */
const SCOPED_VIEWS: Readonly<Record<string, ActivityScope>> = {
  today: 'Today',
  upcoming: 'Upcoming',
  overdue: 'Overdue',
};

@Component({
  selector: 'app-activities-list-page',
  imports: [ActionButton, ActivityStatusSummary, CanDirective, ConfirmDialog, DataTableShell, DateField, EmptyState, EntityAvatar, EntityTabs, ErrorState, FilterBar, LoadingState, OwnerAvatar, PageHeader, ReactiveFormsModule, RouterLink, SelectField, SortableHeader, StatusPill],
  templateUrl: './activities-list.html',
  styleUrl: './activities-list.scss',
})
export class ActivitiesListPage {
  private readonly activities = inject(ActivitiesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly users = inject(UsersLookupService);
  private readonly preferences = inject(UserPreferencesService);
  private readonly refresh = inject(ActivityRefreshService);
  protected readonly auth = inject(AuthService);
  protected readonly viewport = inject(ViewportService);
  protected readonly typeOptions = ACTIVITY_TYPE_OPTIONS;
  protected readonly statusOptions = ACTIVITY_STATUS_OPTIONS;
  protected readonly priorityOptions = ACTIVITY_PRIORITY_OPTIONS;
  protected readonly viewOptions = ACTIVITY_VIEW_OPTIONS;

  /**
   * O catálogo de desfechos, no formato do diálogo de confirmação.
   *
   * Motivo classificado em vez de texto livre: "sem resposta", "Sem Resposta" e "ninguém
   * atendeu" viram três respostas diferentes para a mesma coisa, e nenhuma chega a relatório.
   */
  protected readonly outcomeOptions = ACTIVITY_OUTCOME_OPTIONS.map((option) => ({
    id: option.value,
    label: option.label,
  }));

  /** A atividade cuja conclusão está sendo confirmada. */
  protected readonly completing = signal<ActivityDto | null>(null);

  /** As visões como abas do Design System: o teclado e o `role` vêm da primitiva. */
  protected readonly viewTabs: readonly EntityTabItem[] = ACTIVITY_VIEW_OPTIONS.map((option) => ({
    id: option.value,
    label: option.label,
  }));

  protected onViewChange(id: string): void {
    this.setView(this.coerceView(id));
  }

  protected viewHint(): string {
    return this.viewOptions.find((option) => option.value === this.view)?.hint ?? '';
  }

  /**
   * A grade da semana só aparece quando há o que colocar nela.
   *
   * Uma grade de sete dias por dez horas ocupa a tela inteira dizendo "não há nada" — que é
   * a informação menos útil possível ocupando o espaço mais caro da página.
   */
  protected showWeekGrid(): boolean {
    return this.view === 'week' && !this.loading() && this.items().length > 0;
  }

  protected readonly filtersForm: ActivityFilterForm = new FormGroup({
    type: new FormControl('', { nonNullable: true }),
    status: new FormControl('', { nonNullable: true }),
    priority: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
    from: new FormControl('', { nonNullable: true }),
    to: new FormControl('', { nonNullable: true }),
  });

  protected readonly page = signal<{
    items?: ActivityDto[];
    total?: number;
    page?: number;
    pageSize?: number;
  } | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);

  protected readonly ownerSelectOptions = computed<readonly SelectOption[]>(() =>
    this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  );
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected currentPage = 1;
  protected pageSize = 20;
  protected sortBy: ActivitySortColumn = 'dueAt';
  protected sortDir: DataTableSort['sortDir'] = 'asc';
  protected view: ActivityView = 'today';
  protected selectedWeekStart = weekStartFor(new Date());

  constructor() {
    this.refresh.changed$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.load());

    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.currentPage = pageFromUrl(params);
      this.pageSize = pageSizeFromUrl(params);
      const sort = sortFromUrl(params, ACTIVITY_SORT_COLUMNS, { sortBy: 'dueAt', sortDir: 'asc' });
      this.sortBy = sort.sortBy;
      this.sortDir = sort.sortDir;
      this.view = this.coerceView(params.get('view'));
      this.selectedWeekStart = this.resolveWeekStart(params.get('weekStart'), params.get('from'));
      const range = this.normalizedFilterRange(params.get('from'), params.get('to'), this.view);
      this.filtersForm.setValue(
        {
          type: params.get('type') ?? '',
          status: params.get('status') ?? '',
          priority: params.get('priority') ?? '',
          ownerId: params.get('ownerId') ?? '',
          from: range.from,
          to: range.to,
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected items(): readonly ActivityDto[] {
    return this.page()?.items ?? [];
  }

  /**
   * O que a visão mostra.
   *
   * Sem recorte no cliente: o servidor já devolveu o conjunto certo. Filtrar de novo aqui
   * faria a página exibir menos do que o total anunciado, e a paginação passaria a mentir.
   */
  protected visibleItems(): readonly ActivityDto[] {
    return this.items();
  }

  protected overdueItems(): readonly ActivityDto[] {
    return this.items().filter((activity) => isActivityOverdue(activity));
  }

  protected totalCount(): number {
    return this.page()?.total ?? this.items().length;
  }

  protected openCount(): number {
    return this.items().filter((activity) => isActivityOpen(activity)).length;
  }

  protected highPriorityCount(): number {
    return this.items().filter((activity) => isHighPriorityActivity(activity)).length;
  }

  protected ownerCount(): number {
    return this.items().filter((activity) => activity.ownerUserId).length;
  }

  /** Rótulo do estado vazio, dito na linguagem da visão que está aberta. */
  protected emptyTitle(): string {
    switch (this.view) {
      case 'today':
        return 'Nada vence hoje';
      case 'upcoming':
        return 'Nada agendado para depois de hoje';
      case 'overdue':
        return 'Nenhuma atividade atrasada';
      case 'week':
        return 'Semana sem atividades';
      default:
        return 'Nenhuma atividade encontrada';
    }
  }

  protected emptyMessage(): string {
    switch (this.view) {
      case 'today':
        return 'Aproveite para agendar o próximo passo de um negócio que está parado.';
      case 'upcoming':
        return 'Agende o próximo contato antes que ele dependa de alguém lembrar.';
      case 'overdue':
        return 'Sua agenda está em dia.';
      case 'week':
        return 'Nenhum compromisso nesta semana. Use as setas para olhar outra.';
      default:
        return 'Ajuste os filtros ou registre a primeira atividade deste recorte.';
    }
  }

  protected ownerLabel(ownerId: string | null | undefined): string {
    if (!ownerId) {
      return 'Sem responsável';
    }

    return (
      this.ownerOptions().find((owner) => owner.id === ownerId)?.label ??
      'Responsável não encontrado'
    );
  }

  protected ownerEmail(ownerId: string | null | undefined): string {
    return this.ownerOption(ownerId)?.email ?? '';
  }

  protected ownerRoles(ownerId: string | null | undefined): readonly string[] {
    return this.ownerOption(ownerId)?.roles ?? [];
  }

  protected typeLabel(type: ActivityType | string | null | undefined): string {
    return this.typeOptions.find((option) => option.value === type)?.label ?? 'Atividade';
  }

  protected relatedLabel(activity: ActivityDto): string {
    return (
      activity.opportunityTitle ||
      activity.companyName ||
      activity.contactName ||
      activity.leadName ||
      'Sem vínculo'
    );
  }

  protected activityTime(activity: ActivityDto): string {
    const date = activityDate(activity);
    return date ? zonedTimeLabel(date, this.timeZone()) : '--:--';
  }

  protected activityDateLabel(activity: ActivityDto): string {
    const date = activityDate(activity);
    if (!date) {
      return 'Sem prazo';
    }

    return zonedDateLabel(date, this.timeZone());
  }

  /**
   * O estado real, e o atraso como informação separada.
   *
   * Antes "atrasada" ocupava o lugar do status e escondia se a atividade estava aberta ou em
   * andamento. São duas perguntas diferentes: em que ponto do ciclo ela está, e se o prazo
   * já passou.
   */
  protected statusLabel(activity: ActivityDto): string {
    return this.statusOptions.find((option) => option.value === activity.status)?.label ?? 'Aberta';
  }

  protected statusTone(activity: ActivityDto): StatusPillTone {
    switch (activity.status) {
      case 'Done':
        return 'success';
      case 'Cancelled':
        return 'neutral';
      case 'InProgress':
        return 'warning';
      default:
        return isActivityOverdue(activity) ? 'danger' : 'brand';
    }
  }

  protected isOverdue(activity: ActivityDto): boolean {
    return isActivityOverdue(activity);
  }

  /** Quantos dias de atraso, para o cartão dizer o tamanho do problema sem usar cor. */
  protected overdueDays(activity: ActivityDto): number {
    const dueAt = activityDate(activity);
    if (!dueAt) return 0;

    const days = Math.floor((Date.now() - dueAt.getTime()) / 86_400_000);
    return days < 0 ? 0 : days;
  }

  protected overdueLabel(activity: ActivityDto): string {
    const days = this.overdueDays(activity);
    if (days === 0) return 'Venceu hoje';
    return days === 1 ? 'Atrasada há 1 dia' : `Atrasada há ${days} dias`;
  }

  protected priorityLabel(activity: ActivityDto): string {
    return (
      this.priorityOptions.find((option) => option.value === activity.priority)?.label ?? 'Normal'
    );
  }

  /**
   * Marca textual da prioridade.
   *
   * O critério de aceite pede que prioridade seja distinguível sem depender de cor. Um `!!`
   * ao lado do assunto é lido por quem não distingue vermelho de laranja e por quem está no
   * sol olhando o celular.
   */
  protected priorityMark(activity: ActivityDto): string {
    return this.priorityOptions.find((option) => option.value === activity.priority)?.mark ?? '';
  }

  protected isPriorityVisible(activity: ActivityDto): boolean {
    return this.priorityMark(activity) !== '';
  }

  protected recurrenceLabel(activity: ActivityDto): string {
    if (!activity.recurrence || activity.recurrence === 'None') return '';
    const every =
      activity.recurrenceInterval && activity.recurrenceInterval > 1
        ? `a cada ${activity.recurrenceInterval} `
        : '';

    switch (activity.recurrence) {
      case 'Daily':
        return every ? `Repete ${every}dias` : 'Repete todo dia';
      case 'Weekly':
        return every ? `Repete ${every}semanas` : 'Repete toda semana';
      case 'Monthly':
        return every ? `Repete ${every}meses` : 'Repete todo mês';
      default:
        return '';
    }
  }

  protected weekDays(): readonly Date[] {
    return weekDays(this.selectedWeekStart);
  }

  protected dayLabel(day: Date): string {
    return day.toLocaleDateString('pt-BR', { weekday: 'short' }).replace('.', '').toUpperCase();
  }

  protected weekRangeLabel(): string {
    return weekRangeLabel(this.selectedWeekStart);
  }

  protected activitiesForDay(day: Date): readonly ActivityDto[] {
    return this.items().filter((activity) => {
      const date = activityDate(activity);
      return date && zonedDateKey(date, this.timeZone()) === dateParam(day);
    });
  }

  protected weekHours(): readonly number[] {
    const hours = new Set<number>();

    for (let hour = 8; hour <= 17; hour += 1) {
      hours.add(hour);
    }

    for (const day of this.weekDays()) {
      for (const activity of this.activitiesForDay(day)) {
        const date = activityDate(activity);
        if (date) {
          hours.add(zonedHour(date, this.timeZone()));
        }
      }
    }

    return Array.from(hours).sort((a, b) => a - b);
  }

  protected activitiesForHour(day: Date, hour: number): readonly ActivityDto[] {
    return this.activitiesForDay(day).filter((activity) => {
      const date = activityDate(activity);
      return date ? zonedHour(date, this.timeZone()) === hour : false;
    });
  }

  protected activityTone(activity: ActivityDto): string {
    if (activity.status === 'Done') {
      return 'done';
    }

    if (this.overdueItems().some((item) => item.id === activity.id)) {
      return 'overdue';
    }

    return activity.type === 'Meeting' ? 'meeting' : activity.type === 'Call' ? 'call' : 'task';
  }

  protected isHighPriority(activity: ActivityDto): boolean {
    return isHighPriorityActivity(activity);
  }

  protected setView(view: ActivityView): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        view,
        weekStart: dateParam(this.selectedWeekStart),
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected applyFilters(): void {
    const value = this.filtersForm.getRawValue();
    if (this.view === 'week') {
      this.goToWeek(this.resolveWeekStart(null, value.from));
      return;
    }

    const range = this.normalizedFilterRange(value.from, value.to, this.view);
    this.filtersForm.patchValue(range);

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.baseFilterQueryParams(range),
        view: this.view,
        weekStart: dateParam(this.selectedWeekStart),
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected syncWeekFromInput(): void {
    const start = this.resolveWeekStart(null, this.filtersForm.controls.from.value);
    this.filtersForm.patchValue({
      from: dateParam(start),
      to: dateParam(addDays(start, 6)),
    });
  }

  protected clearFilters(): void {
    const weekStart = weekStartFor(new Date());
    this.filtersForm.reset({
      type: '',
      status: '',
      priority: '',
      ownerId: '',
      from: this.view === 'week' ? dateParam(weekStart) : '',
      to: this.view === 'week' ? dateParam(addDays(weekStart, 6)) : '',
    });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        view: this.view,
        weekStart: dateParam(weekStart),
        from: this.view === 'week' ? dateParam(weekStart) : null,
        to: this.view === 'week' ? dateParam(addDays(weekStart, 6)) : null,
        page: 1,
        pageSize: this.pageSize,
        sortBy: 'dueAt',
        sortDir: 'asc',
      },
    });
  }

  protected changePage(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        view: this.view,
        weekStart: dateParam(this.selectedWeekStart),
        page,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected changeSort(sort: DataTableSort): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        view: this.view,
        weekStart: dateParam(this.selectedWeekStart),
        page: 1,
        pageSize: this.pageSize,
        sortBy: sort.sortBy,
        sortDir: sort.sortDir,
      },
    });
  }

  protected goToPreviousWeek(): void {
    this.goToWeek(addDays(this.selectedWeekStart, -7));
  }

  protected goToNextWeek(): void {
    this.goToWeek(addDays(this.selectedWeekStart, 7));
  }

  protected goToCurrentWeek(): void {
    this.goToWeek(weekStartFor(new Date()));
  }

  /**
   * Abre a conclusão pedindo o desfecho.
   *
   * Concluir sem registrar resultado grava a mesma linha para "o cliente topou" e "liguei
   * três vezes e ninguém atendeu" — e a distinção é irrecuperável depois.
   */
  protected askToComplete(activity: ActivityDto): void {
    if (!activity.id || !this.auth.can('activities.complete')) return;
    this.completing.set(activity);
  }

  protected cancelCompletion(): void {
    this.completing.set(null);
  }

  protected confirmCompletion(decision: ConfirmDecision): void {
    const activity = this.completing();
    this.completing.set(null);
    if (!activity?.id) return;

    this.activities
      .complete(activity.id, decision.reasonId as ActivityOutcome, decision.detail)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.toasts.success('Atividade concluída', 'O resultado ficou registrado no histórico.');
      });
  }

  protected start(activity: ActivityDto): void {
    if (!activity.id || !this.auth.can('activities.write')) return;
    this.activities
      .start(activity.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() =>
        this.toasts.success('Atividade iniciada', 'Ela segue aberta na sua agenda.'),
      );
  }

  protected createAt(day: Date, hour: number): void {
    if (!this.auth.can('activities.write')) return;
    const scheduledAt = zonedInputToUtc(
      `${dateParam(day)}T${String(hour).padStart(2, '0')}:00`,
      this.timeZone(),
    );
    void this.router.navigate(['/app/activities/new'], {
      queryParams: scheduledAt ? { scheduledAt } : undefined,
    });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.activities
      .search({
        ...this.serviceFilters(),
        page: this.currentPage,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar as atividades.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => this.page.set(page));
  }

  private filterQueryParams(): Params {
    return this.baseFilterQueryParams(this.normalizedFilterRange());
  }

  private baseFilterQueryParams(range: { from: string; to: string }): Params {
    const value = this.filtersForm.getRawValue();
    const scoped = SCOPED_VIEWS[this.view] !== undefined;
    return {
      type: value.type || null,
      status: value.status || null,
      priority: value.priority || null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : null,

      // Visão recortada não carrega intervalo na URL: um `from`/`to` sobrando ali reapareceria
      // ao voltar para a Lista e recortaria um período que ninguém pediu.
      from: scoped ? null : range.from || null,
      to: scoped ? null : range.to || null,
    };
  }

  /**
   * O que vai para o servidor.
   *
   * As visões recortadas mandam `scope` e não mandam intervalo: quem decide onde "hoje"
   * começa é o servidor, no fuso de quem pergunta. As visões de data (`week`, `list`)
   * continuam mandando o intervalo, que é o que elas significam.
   */
  private serviceFilters(): ActivityFilters {
    const value = this.filtersForm.getRawValue();
    const scope = SCOPED_VIEWS[this.view];

    const base: ActivityFilters = {
      type: (value.type || null) as ActivityType | null,
      status: (value.status || null) as ActivityStatus | null,
      priority: (value.priority || null) as ActivityPriority | null,
      ownerId: this.auth.can('users.read') ? value.ownerId || null : this.auth.user()?.id || null,
      timeZone: this.timeZone(),
    };

    if (scope) {
      return { ...base, scope };
    }

    const range = this.normalizedFilterRange();
    const utcRange = zonedDateRangeUtc(range.from, range.to, this.timeZone());
    return { ...base, from: utcRange.from, to: utcRange.to };
  }

  private resolveWeekStart(weekStart: string | null, from: string | null): Date {
    return weekStartFor(parseDateParam(weekStart) ?? parseDateParam(from) ?? new Date());
  }

  private normalizedFilterRange(
    rawFrom: string | null = this.filtersForm.controls.from.value,
    rawTo: string | null = this.filtersForm.controls.to.value,
    view = this.view,
  ): { from: string; to: string } {
    if (SCOPED_VIEWS[view]) {
      return { from: '', to: '' };
    }

    if (view === 'week') {
      const start = this.resolveWeekStart(null, rawFrom || dateParam(this.selectedWeekStart));
      return {
        from: dateParam(start),
        to: dateParam(addDays(start, 6)),
      };
    }

    const from = parseDateParam(rawFrom);
    const to = parseDateParam(rawTo);

    if (!from && !to) {
      const today = todayDateParam(this.timeZone());
      return { from: shiftMonth(today, -1), to: shiftMonth(today, 1) };
    }

    if (from && to && from.getTime() > to.getTime()) {
      return { from: rawTo || '', to: rawFrom || '' };
    }

    return { from: rawFrom || '', to: rawTo || '' };
  }

  private goToWeek(weekStart: Date): void {
    const start = weekStartFor(weekStart);
    const end = addDays(start, 6);

    this.filtersForm.patchValue({
      from: dateParam(start),
      to: dateParam(end),
    });

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.baseFilterQueryParams({
          from: dateParam(start),
          to: dateParam(end),
        }),
        view: 'week',
        weekStart: dateParam(start),
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  private coerceView(value: string | null): ActivityView {
    return ACTIVITY_VIEW_OPTIONS.some((option) => option.value === value)
      ? (value as ActivityView)
      : 'today';
  }

  private ownerOption(ownerId: string | null | undefined): OwnerOption | undefined {
    return ownerId ? this.ownerOptions().find((owner) => owner.id === ownerId) : undefined;
  }

  private timeZone(): string {
    return this.preferences.preferences().timeZone;
  }
}
