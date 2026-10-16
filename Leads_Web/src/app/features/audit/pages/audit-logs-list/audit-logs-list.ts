import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { DataTableShell, type DataTableSort } from '@shared/ui/data-table-shell/data-table-shell';
import { PageHeader } from '@shared/ui/page-header/page-header';

import { AuditLogFiltersComponent } from '../../components/audit-log-filters/audit-log-filters';
import { AuditLogRow } from '../../components/audit-log-row/audit-log-row';
import type { AuditLogDto, AuditLogFilters } from '../../models/audit-logs.models';
import { AuditLogsService } from '../../services/audit-logs.service';
import { pageFromUrl, pageSizeFromUrl, sortFromUrl } from '@core/navigation/list-url-state';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';

/**
 * As colunas que esta listagem realmente ordena.
 *
 * A URL e entrada de fora: sem essa lista, `?sortBy=` com qualquer texto chegava a API como
 * pedido legitimo, e o `as` na leitura dizia ao compilador que estava tudo certo.
 */
const SORT_COLUMNS = ['occurredAt', 'action', 'actorEmail', 'entityType'] as const;

@Component({
  selector: 'app-audit-logs-list-page',
  imports: [AuditLogFiltersComponent, AuditLogRow, DataTableShell, PageHeader, SortableHeader],
  templateUrl: './audit-logs-list.html',
  styleUrl: './audit-logs-list.scss',
})
export class AuditLogsListPage {
  private readonly auditLogsService = inject(AuditLogsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly auditLogs = signal<readonly AuditLogDto[]>([]);
  protected readonly total = signal(0);
  protected readonly filters = signal<AuditLogFilters>({
    page: 1,
    pageSize: 20,
    sortBy: 'occurredAt',
    sortDir: 'desc',
  });

  /**
   * Ordenacao resolvida para os cabecalhos.
   *
   * `AuditLogFilters` declara `sortBy`/`sortDir` como opcionais - a URL pode simplesmente nao
   * traze-los -, entao o valor cru nao serve para um input que exige a coluna e a direcao. Os
   * padroes aqui sao os mesmos que `sortFromUrl` ja aplica ao ler a URL; resolver num lugar so
   * evita repetir `?? 'occurredAt'` em cada um dos quatro cabecalhos.
   */
  protected readonly sortBy = computed(() => this.filters().sortBy ?? 'occurredAt');
  protected readonly sortDir = computed<DataTableSort['sortDir']>(
    () => this.filters().sortDir ?? 'desc',
  );

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const nextFilters: AuditLogFilters = {
        page: pageFromUrl(params),
        pageSize: pageSizeFromUrl(params),
        entityType: params.get('entityType'),
        entityId: params.get('entityId'),
        actorUserId: params.get('actorUserId'),
        from: params.get('from'),
        to: params.get('to'),
        action: params.get('action'),
        ...sortFromUrl(params, SORT_COLUMNS, { sortBy: 'occurredAt', sortDir: 'desc' }),
      };

      this.filters.set(nextFilters);
      this.load(nextFilters);
    });
  }

  protected applyFilters(filters: AuditLogFilters): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        ...this.filters(),
        ...filters,
        page: 1,
      },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        page: 1,
        pageSize: this.filters().pageSize,
        sortBy: 'occurredAt',
        sortDir: 'desc',
      },
    });
  }

  protected changePage(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page },
      queryParamsHandling: 'merge',
    });
  }

  protected changeSort(sort: DataTableSort): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { sortBy: sort.sortBy, sortDir: sort.sortDir, page: 1 },
      queryParamsHandling: 'merge',
    });
  }

  protected openDetail(log: AuditLogDto): void {
    void this.router.navigate(['/app/audit-logs', log.id], { state: { auditLog: log } });
  }

  private load(filters: AuditLogFilters): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.auditLogsService
      .search(filters)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar os logs de auditoria com os filtros atuais.');
          return of({ items: [], total: 0, page: filters.page, pageSize: filters.pageSize });
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        this.auditLogs.set(page.items ?? []);
        this.total.set(page.total ?? 0);
      });
  }
}
