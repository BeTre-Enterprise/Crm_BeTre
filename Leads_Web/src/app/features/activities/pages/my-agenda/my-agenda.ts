import { Component, DestroyRef, inject, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { UserPreferencesService } from '@core/preferences/user-preferences.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { CanDirective } from '@shared/directives/can.directive';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { ActivityCard } from '../../components/activity-card/activity-card';
import { ACTIVITY_OUTCOME_OPTIONS, AGENDA_FILTER_OPTIONS } from '../../models/activities.models';
import type {
  ActivityOutcome,
  MyAgendaFilter,
  MyAgendaItemDto,
  MyAgendaResponse,
} from '../../models/activities.models';
import { ActivitiesService } from '../../services/activities.service';
import { ActivityRefreshService } from '../../services/activity-refresh.service';
import { zonedDateRangeUtc } from '../../utils/activity-time-zone.utils';
import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';
import { ConfirmDialog, type ConfirmDecision } from '@shared/ui/dialogs/confirm-dialog';
import { pageFromUrl, pageSizeFromUrl } from '@core/navigation/list-url-state';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

@Component({
  selector: 'app-my-agenda-page',
  imports: [ActivityCard, CanDirective, ConfirmDialog, DateField, EmptyState, ErrorState, FilterBar, InlineMessage, LoadingState, PageHeader, ReactiveFormsModule, RouterLink, SelectField],
  templateUrl: './my-agenda.html',
  styleUrl: './my-agenda.scss',
})
export class MyAgendaPage {
  private readonly activities = inject(ActivitiesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly users = inject(UsersLookupService);
  private readonly preferences = inject(UserPreferencesService);
  private readonly refresh = inject(ActivityRefreshService);
  protected readonly auth = inject(AuthService);
  protected readonly filterOptions = AGENDA_FILTER_OPTIONS;

  protected readonly form = new FormGroup({
    from: new FormControl('', { nonNullable: true }),
    to: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
  });
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);

  protected readonly ownerSelectOptions = computed<readonly SelectOption[]>(() =>
    this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  );
  protected readonly agenda = signal<MyAgendaResponse | null>(null);
  protected readonly loading = signal(true);
  protected readonly completing = signal<MyAgendaItemDto | null>(null);
  protected readonly outcomeOptions = ACTIVITY_OUTCOME_OPTIONS.map((option) => ({
    id: option.value,
    label: option.label,
  }));
  protected readonly errorMessage = signal('');
  protected filter: MyAgendaFilter = 'All';
  protected currentPage = 1;
  protected pageSize = 20;

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));
    this.refresh.changed$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.load());

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.filter = (params.get('filter') || 'All') as MyAgendaFilter;
      this.currentPage = pageFromUrl(params);
      this.pageSize = pageSizeFromUrl(params);
      this.form.setValue(
        {
          from: params.get('from') ?? '',
          to: params.get('to') ?? '',
          ownerId: this.auth.can('users.read') ? (params.get('ownerId') ?? '') : '',
        },
        { emitEvent: false },
      );
      this.load();
    });
  }

  protected items(): readonly MyAgendaItemDto[] {
    return this.agenda()?.items ?? [];
  }

  protected overdue(): readonly MyAgendaItemDto[] {
    return this.items().filter((item) => item.isOverdue && item.status !== 'Done');
  }

  protected today(): readonly MyAgendaItemDto[] {
    return this.items().filter((item) => item.isDueToday && item.status !== 'Done');
  }

  protected upcoming(): readonly MyAgendaItemDto[] {
    return this.items().filter(
      (item) => !item.isOverdue && !item.isDueToday && item.status !== 'Done',
    );
  }

  protected done(): readonly MyAgendaItemDto[] {
    return this.items().filter((item) => item.status === 'Done');
  }

  protected setFilter(filter: MyAgendaFilter): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { ...this.form.getRawValue(), filter, page: 1, pageSize: this.pageSize },
    });
  }

  protected applyPeriod(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.form.getRawValue(),
        filter: this.filter,
        page: 1,
        pageSize: this.pageSize,
      },
    });
  }

  protected clearPeriod(): void {
    this.form.reset({ from: '', to: '', ownerId: '' });
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { filter: this.filter, page: 1, pageSize: this.pageSize },
    });
  }

  /**
   * Abre a conclusão pedindo o desfecho.
   *
   * A agenda é onde a conclusão acontece mais vezes no dia, e é justamente por isso que ela
   * não pode ser o caminho que grava resultado nenhum.
   */
  protected askToComplete(activity: MyAgendaItemDto): void {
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

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    const period = this.form.getRawValue();
    const utcRange = zonedDateRangeUtc(
      period.from,
      period.to,
      this.preferences.preferences().timeZone,
    );
    this.activities
      .agenda({
        filter: this.filter,
        page: this.currentPage,
        pageSize: this.pageSize,
        from: utcRange.from,
        to: utcRange.to,
        ownerId: this.auth.can('users.read') ? period.ownerId || null : null,
        timeZone: this.preferences.preferences().timeZone,
      })
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar sua agenda.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((agenda) => this.agenda.set(agenda));
  }
}
