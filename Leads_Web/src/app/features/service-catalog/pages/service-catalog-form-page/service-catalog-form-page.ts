import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { ToastService } from '@core/services/toast.service';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { ServiceCatalogForm } from '../../components/service-catalog-form/service-catalog-form';
import type {
  ServiceCatalogItemDto,
  ServiceCatalogUpsertRequest,
} from '../../models/service-catalog.models';
import { ServiceCatalogService } from '../../services/service-catalog.service';

@Component({
  selector: 'app-service-catalog-form-page',
  imports: [ErrorState, LoadingState, PageHeader, ServiceCatalogForm],
  templateUrl: './service-catalog-form-page.html',
})
export class ServiceCatalogFormPage {
  private readonly serviceCatalog = inject(ServiceCatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly item = signal<ServiceCatalogItemDto | null>(null);

  constructor() {
    if (!this.isEdit) return;

    this.serviceCatalog
      .getById(this.id ?? '')
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o serviço do catálogo.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((item) => this.item.set(item));
  }

  protected save(body: ServiceCatalogUpsertRequest): void {
    this.saving.set(true);
    this.formErrors.set([]);
    const request$ = this.isEdit
      ? this.serviceCatalog.update(this.id ?? '', body)
      : this.serviceCatalog.create(body);

    request$
      .pipe(
        catchError(() => {
          this.formErrors.set(['Não foi possível salvar o serviço do catálogo.']);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((item) => {
        if (item?.id) {
          this.toasts.success('Serviço salvo', 'Catálogo de serviços atualizado.');
          void this.router.navigate(['/app/service-catalog', item.id]);
        }
      });
  }

  protected cancel(): void {
    void this.router.navigate(
      this.isEdit ? ['/app/service-catalog', this.id] : ['/app/service-catalog'],
    );
  }
}
