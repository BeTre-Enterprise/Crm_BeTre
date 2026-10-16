import { Component, DestroyRef, inject, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, EMPTY, finalize, of } from 'rxjs';

import type {
  LeadAdminListItem,
  LeadPriority,
  LeadStatus,
  PagedLeadAdminList,
} from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import { LatestRequest } from '@shared/utils/latest-request';
import { CanDirective } from '@shared/directives/can.directive';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { DataTableShell } from '@shared/ui/data-table-shell/data-table-shell';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { EntityAvatar } from '@shared/ui/entity-avatar/entity-avatar';
import { OwnerAvatar } from '@shared/ui/owner-avatar/owner-avatar';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';

import { LeadsService } from '../../services/leads.service';
import { LeadStatusBadge } from '../../components/lead-status-badge/lead-status-badge';
import {
  LEAD_PRIORITIES,
  LEAD_PRIORITY_LABELS,
  LeadPriorityBadge,
} from '../../components/lead-priority-badge/lead-priority-badge';
import { LeadScoreDetail } from '../../components/lead-score-detail/lead-score-detail';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { Listbox } from '@shared/ui/forms/listbox/listbox';
import { RelativeDatePipe } from '@shared/pipes/relative-date.pipe';
import { FilterChips } from '@shared/ui/filter-chips/filter-chips';
import type { FilterChipItem } from '@shared/ui/filter-chips/filter-chips';
import { DateField } from '@shared/ui/forms/date-field/date-field';

/**
 * Um recorte nomeado da fila.
 *
 * O preset escreve os filtros na URL em vez de guardar um modo em memória: assim o link
 * colado no chat abre a mesma fila para a outra pessoa, e o botão voltar do navegador
 * desfaz o recorte em vez de sair da tela.
 */
interface QueuePreset {
  readonly id: string;
  readonly label: string;
  readonly hint: string;
  readonly params: Params;
}

const STALE_DAYS = 7;

const PRESETS: readonly QueuePreset[] = [
  {
    id: 'all',
    label: 'Fila completa',
    hint: 'Tudo que está aberto, na ordem de quem precisa de alguém primeiro.',
    params: {},
  },
  {
    id: 'new',
    label: 'Novos',
    hint: 'Chegaram e ninguém tocou ainda.',
    params: { status: 'Created' },
  },
  {
    id: 'to-qualify',
    label: 'Para qualificar',
    hint: 'Já houve contato e a decisão de qualificar ou descartar continua em aberto.',
    params: { status: 'Emailed' },
  },
  {
    id: 'unassigned',
    label: 'Sem responsável',
    hint: 'Ninguém está trabalhando estes leads — a fila que some por não ter dono.',
    params: { unassigned: true },
  },
  {
    id: 'stale',
    label: 'Sem atividade recente',
    hint: `Sem nenhuma interação há ${STALE_DAYS} dias ou mais.`,
    params: { staleForDays: STALE_DAYS },
  },
  {
    id: 'discarded',
    label: 'Desqualificados',
    hint: 'Saíram da fila; ficam consultáveis para entender o que não vira negócio.',
    params: { status: 'Discarded' },
  },
];

/**
 * Como a fila é ordenada.
 *
 * O padrão é prioridade — a API desempata por score e depois por chegada, então o topo é
 * quem precisa de alguém hoje. Ordenar por data de criação responde "o que chegou por
 * último", que é outra pergunta e a errada para começar o dia.
 */
const SORTS = [
  { id: 'priority', label: 'Prioridade', sortBy: 'priority', sortDir: 'desc' },
  { id: 'score', label: 'Score', sortBy: 'score', sortDir: 'desc' },
  { id: 'createdAt', label: 'Mais recentes', sortBy: 'createdAt', sortDir: 'desc' },
  { id: 'oldest', label: 'Mais antigos', sortBy: 'createdAt', sortDir: 'asc' },
] as const;

/**
 * As colunas que a listagem de leads realmente ordena — as dos presets acima, e nada mais.
 *
 * A URL e entrada de fora: sem essa lista, `?sortBy=passwordHash` chegava a API como pedido
 * legitimo, e o `as 'createdAt'` da chamada dizia ao compilador que estava tudo certo.
 */
const SORT_COLUMNS = ['priority', 'score', 'createdAt'] as const;

type SortColumn = (typeof SORT_COLUMNS)[number];

@Component({
  selector: 'app-leads-list-page',
  imports: [ActionButton, CanDirective, ConfirmDialog, DataTableShell, DateField, EntityAvatar, FilterBar, FilterChips, FormField, LeadPriorityBadge, LeadScoreDetail, LeadStatusBadge, Listbox, OwnerAvatar, PageHeader, ReactiveFormsModule, RelativeDatePipe, RouterLink, SelectField, TextField],
  templateUrl: './leads-list.html',
  styleUrl: './leads-list.scss',
})
export class LeadsListPage {
  private readonly leads = inject(LeadsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly users = inject(UsersLookupService);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly presets = PRESETS;
  protected readonly sorts = SORTS;

  /** Os mesmos presets no formato que o `app-filter-chips` consome. A dica vira `title`. */
  protected readonly presetChips: readonly FilterChipItem[] = PRESETS.map((preset) => ({
    id: preset.id,
    label: preset.label,
    hint: preset.hint,
  }));

  protected readonly sortOptions: readonly SelectOption[] = SORTS.map((sort) => ({
    value: sort.id,
    label: sort.label,
  }));

  /** No cartao "sem responsavel" e uma escolha, e nao o filtro "todos". */
  protected readonly cardOwnerOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: 'Sem responsável' },
    ...this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  ]);

  protected readonly ownerFilterOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: 'Todos os responsáveis' },
    ...this.ownerOptions().map((owner) => ({ value: owner.id, label: owner.label })),
  ]);
  protected readonly priorities = LEAD_PRIORITIES;
  protected readonly priorityLabels = LEAD_PRIORITY_LABELS;

  protected readonly priorityOptions: readonly SelectOption[] = LEAD_PRIORITIES.map((priority) => ({
    value: priority,
    label: LEAD_PRIORITY_LABELS[priority],
  }));

  protected readonly filtersForm = new FormGroup({
    status: new FormControl<LeadStatus | ''>('', { nonNullable: true }),
    priority: new FormControl<LeadPriority | ''>('', { nonNullable: true }),
    minScore: new FormControl('', { nonNullable: true }),
    staleForDays: new FormControl('', { nonNullable: true }),
    unassigned: new FormControl(false, { nonNullable: true }),
    from: new FormControl('', { nonNullable: true }),
    to: new FormControl('', { nonNullable: true }),
    source: new FormControl('', { nonNullable: true }),
    service: new FormControl('', { nonNullable: true }),
    company: new FormControl('', { nonNullable: true }),
    ownerId: new FormControl('', { nonNullable: true }),
  });

  protected readonly page = signal<PagedLeadAdminList | null>(null);
  protected readonly ownerOptions = signal<readonly OwnerOption[]>([]);
  protected readonly loading = signal(true);
  protected readonly deleting = signal(false);
  protected readonly savingId = signal<string | null>(null);
  protected readonly errorMessage = signal('');
  protected readonly leadToDelete = signal<LeadAdminListItem | null>(null);
  protected currentPage = 1;
  protected pageSize = 20;
  protected sortBy: SortColumn = 'priority';
  protected sortDir: 'asc' | 'desc' = 'desc';

  constructor() {
    this.users
      .getOwnerOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => this.ownerOptions.set(options));

    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.currentPage = pageFromUrl(params);
      this.pageSize = pageSizeFromUrl(params);
      const sort = sortFromUrl(params, SORT_COLUMNS, { sortBy: 'priority', sortDir: 'desc' });
      this.sortBy = sort.sortBy;
      this.sortDir = sort.sortDir;

      this.filtersForm.setValue(
        {
          status: (params.get('status') as LeadStatus | null) ?? '',
          priority: (params.get('priority') as LeadPriority | null) ?? '',
          minScore: params.get('minScore') ?? '',
          staleForDays: params.get('staleForDays') ?? '',
          unassigned: params.get('unassigned') === 'true',
          from: params.get('from') ?? '',
          to: params.get('to') ?? '',
          source: params.get('source') ?? '',
          service: params.get('service') ?? '',
          company: params.get('company') ?? '',
          ownerId: params.get('ownerId') ?? '',
        },
        { emitEvent: false },
      );

      this.load();
    });
  }

  protected items(): readonly LeadAdminListItem[] {
    return this.page()?.items ?? [];
  }

  /**
   * O preset ativo é derivado dos filtros, não guardado à parte.
   *
   * Guardar os dois significa mantê-los sincronizados para sempre; na primeira divergência
   * a tela destaca um recorte e mostra outro.
   */
  protected activePreset(): string {
    const value = this.filtersForm.getRawValue();

    const match = this.presets.find(
      (preset) =>
        preset.id !== 'all' &&
        String(preset.params['status'] ?? '') === value.status &&
        Boolean(preset.params['unassigned']) === value.unassigned &&
        String(preset.params['staleForDays'] ?? '') === value.staleForDays,
    );

    if (match) return match.id;

    const untouched = !value.status && !value.unassigned && !value.staleForDays;

    return untouched ? 'all' : '';
  }

  /** O componente devolve o id; a tela resolve o preset. */
  protected applyPresetById(id: string): void {
    const preset = this.presets.find((candidate) => candidate.id === id);
    if (preset) this.applyPreset(preset);
  }

  protected applyPreset(preset: QueuePreset): void {
    // O preset troca o recorte inteiro: manter o status anterior por baixo produziria
    // combinações que ninguém pediu ("sem responsável" + "desqualificados" = fila vazia,
    // sem explicação visível na tela).
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...preset.params,
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected ownerFilterHint(): string {
    return this.filtersForm.value.unassigned
      ? 'O recorte "Sem responsável" já responde por este filtro.'
      : 'Filtra por usuário responsável ativo.';
  }

  /** A dica do recorte ativo; recorte montado a mão pelos filtros não tem dica a dar. */
  protected presetHint(): string {
    return this.presets.find((preset) => preset.id === this.activePreset())?.hint ?? '';
  }

  protected activeSort(): string {
    return (
      this.sorts.find((sort) => sort.sortBy === this.sortBy && sort.sortDir === this.sortDir)?.id ??
      'priority'
    );
  }

  protected changeSortPreset(sortId: string): void {
    const chosen = this.sorts.find((sort) => sort.id === sortId);
    if (!chosen) return;

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        page: 1,
        pageSize: this.pageSize,
        sortBy: chosen.sortBy,
        sortDir: chosen.sortDir,
      },
    });
  }

  protected ownerLabel(ownerId: string | null | undefined): string {
    if (!ownerId) return 'Sem responsável';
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

  protected leadAvatarLabel(lead: LeadAdminListItem): string {
    const name = lead.name?.trim() ?? '';
    if (!name) return 'LD';

    const tokens = name
      .split(/\s+/)
      .filter(Boolean)
      .filter((token) => {
        const lower = token.toLowerCase();
        return /[a-zà-ÿ]/i.test(token) && lower !== 'e2e' && lower !== 'lead';
      });

    if (tokens.length >= 2) {
      return `${tokens[0][0] ?? ''}${tokens[1][0] ?? ''}`.toUpperCase();
    }

    if (tokens.length === 1) {
      return tokens[0].slice(0, 2).toUpperCase();
    }

    const fallback = (lead.email || lead.id || name).replace(/[^a-z0-9]/gi, '');
    return fallback.slice(0, 2).toUpperCase() || 'LD';
  }

  protected avatarTone(lead: LeadAdminListItem): string {
    return this.toneFromSeed(lead.id || lead.email || lead.name || '');
  }

  /**
   * Nunca trabalhado é diferente de trabalhado há muito tempo.
   *
   * Os dois casos aparecem como "sem data" se o texto for o mesmo, e o primeiro é o mais
   * urgente da fila — mostrá-lo como uma lacuna o esconde justamente de quem o procura.
   */
  protected lastTouchLabel(lead: LeadAdminListItem): string {
    if (!lead.lastInteractionAt) return 'Nunca trabalhado';

    const days = this.daysSince(new Date(lead.lastInteractionAt));
    if (days === 0) return 'Trabalhado hoje';
    if (days === 1) return 'Ontem';
    return `Há ${days} dias`;
  }

  protected isCold(lead: LeadAdminListItem): boolean {
    if (lead.status === 'Processed' || lead.status === 'Discarded') return false;
    if (lead.nextActivityAt) return false;
    if (!lead.lastInteractionAt)
      return this.daysSince(new Date(lead.createdAt ?? '')) >= STALE_DAYS;

    return this.daysSince(new Date(lead.lastInteractionAt)) >= STALE_DAYS;
  }

  protected nextActivityLabel(lead: LeadAdminListItem): string {
    if (!lead.nextActivityAt) return 'Nada agendado';

    const due = new Date(lead.nextActivityAt);
    const days = this.daysSince(due);

    if (days > 0) return `Atrasada há ${days} dia(s)`;
    if (days === 0) return 'Agendada para hoje';

    return `Em ${due.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' })}`;
  }

  /** Empresa é o contexto comercial; sem ela, o e-mail é o que resta para reconhecer quem é. */
  protected whoLabel(lead: LeadAdminListItem): string {
    return lead.company || lead.email || 'Sem empresa informada';
  }

  protected interestLabel(lead: LeadAdminListItem): string {
    return lead.service || 'Interesse não declarado';
  }

  protected assignOwner(lead: LeadAdminListItem, ownerUserId: string): void {
    if (!lead.id || !ownerUserId || this.savingId()) return;

    this.savingId.set(lead.id);
    this.leads
      .assignOwner(lead.id, ownerUserId)
      .pipe(
        catchError(() => {
          this.toasts.error('Responsável não atribuído', 'Não foi possível salvar a atribuição.');
          return EMPTY;
        }),
        finalize(() => this.savingId.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.toasts.success('Responsável atribuído', `${lead.name} agora tem dono na fila.`);
        this.load();
      });
  }

  protected changePriority(lead: LeadAdminListItem, value: string): void {
    const priority = value as LeadPriority;
    if (!lead.id || !priority || priority === lead.priority || this.savingId()) return;

    this.savingId.set(lead.id);
    this.leads
      .setPriority(lead.id, priority)
      .pipe(
        catchError(() => {
          this.toasts.error('Prioridade não alterada', 'Não foi possível salvar a prioridade.');
          return EMPTY;
        }),
        finalize(() => this.savingId.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.toasts.success(
          'Prioridade atualizada',
          `${lead.name} agora é ${this.priorityLabels[priority]}.`,
        );
        this.load();
      });
  }

  protected applyFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  /** Qualquer filtro preenchido muda o significado de uma listagem vazia. */
  protected hasActiveFilters(): boolean {
    return Object.values(this.filtersForm.getRawValue()).some(Boolean);
  }

  protected activeAdvancedFilters(): number {
    const value = this.filtersForm.getRawValue();
    return [
      value.company,
      value.service,
      value.source,
      value.from,
      value.to,
      value.ownerId,
      value.priority,
      value.minScore,
    ].filter(Boolean).length;
  }

  protected clearFilters(): void {
    this.filtersForm.reset();

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        page: 1,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected changePage(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filterQueryParams(),
        page,
        pageSize: this.pageSize,
        sortBy: this.sortBy,
        sortDir: this.sortDir,
      },
    });
  }

  protected requestDelete(lead: LeadAdminListItem): void {
    if (!this.auth.can('leads.delete')) {
      return;
    }

    this.leadToDelete.set(lead);
  }

  protected deleteLead(): void {
    const lead = this.leadToDelete();
    if (!lead?.id || this.deleting()) {
      return;
    }

    this.deleting.set(true);
    this.leads
      .delete(lead.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Lead não excluído', 'Não foi possível remover o lead.');
          return EMPTY;
        }),
        finalize(() => this.deleting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.leadToDelete.set(null);
        this.toasts.success('Lead excluído', 'O lead foi removido da lista administrativa.');
        this.load();
      });
  }

  /**
   * Uma busca por vez. Antes, cada mudança de filtro, página ou ordenação assinava uma busca
   * nova sem encerrar a anterior: duas respostas em voo não têm ordem, e a lista podia acabar
   * mostrando o resultado do filtro que a pessoa já havia trocado.
   */
  private readonly leadsRequest = new LatestRequest<PagedLeadAdminList | null>(
    this.destroyRef,
    (page) => {
      this.page.set(page);
      this.loading.set(false);
    },
  );

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.leadsRequest.run(() =>
      this.leads
        .search({
          ...this.filterQueryParams(),
          page: this.currentPage,
          pageSize: this.pageSize,
          sortBy: this.sortBy,
          sortDir: this.sortDir,
        })
        .pipe(
          catchError(() => {
            this.errorMessage.set('Não foi possível carregar os leads.');
            return of(null);
          }),
        ),
    );
  }

  private filterQueryParams(): Params {
    const value = this.filtersForm.getRawValue();

    // `ownerId` e `unassigned` juntos são recusados pela API — são perguntas incompatíveis.
    // A tela resolve antes de perguntar: quem escolheu "sem responsável" não fica com um
    // filtro de responsável pendurado invisivelmente na URL.
    const unassigned = value.unassigned;

    return {
      status: value.status || null,
      priority: value.priority || null,
      minScore: value.minScore || null,
      staleForDays: value.staleForDays || null,
      unassigned: unassigned ? true : null,
      from: value.from || null,
      to: value.to || null,
      source: value.source || null,
      service: value.service || null,
      company: value.company || null,
      ownerId: !unassigned && this.auth.can('users.read') ? value.ownerId || null : null,
    };
  }

  private daysSince(moment: Date): number {
    if (Number.isNaN(moment.getTime())) return 0;

    const today = new Date();
    const startOfToday = new Date(today.getFullYear(), today.getMonth(), today.getDate()).getTime();
    const startOfMoment = new Date(
      moment.getFullYear(),
      moment.getMonth(),
      moment.getDate(),
    ).getTime();

    return Math.floor((startOfToday - startOfMoment) / 86_400_000);
  }

  private toneFromSeed(seed: string): string {
    const tone = [...seed].reduce((acc, char) => acc + char.charCodeAt(0), 0) % 5;
    return String(tone + 1);
  }

  private ownerOption(ownerId: string | null | undefined): OwnerOption | undefined {
    return ownerId ? this.ownerOptions().find((owner) => owner.id === ownerId) : undefined;
  }
}
