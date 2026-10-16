import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of, switchMap } from 'rxjs';

import { PageHeader } from '@shared/ui/page-header/page-header';

import { LaborRoleForm } from '../../components/labor-role-form/labor-role-form';
import type { LaborRoleDto, LaborRoleUpsertRequest } from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';

@Component({
  selector: 'app-labor-role-form-page',
  imports: [LaborRoleForm, PageHeader],
  templateUrl: './labor-role-form-page.html',
  styleUrl: './labor-role-form-page.scss',
})
export class LaborRoleFormPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly rateCard = inject(RateCardService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly role = signal<LaborRoleDto | null>(null);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly apiErrors = signal<readonly string[]>([]);
  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly editing = Boolean(this.id);

  constructor() {
    if (this.id) {
      this.loading.set(true);
      of(this.id)
        .pipe(
          switchMap((id) => this.rateCard.getLaborRole(id)),
          catchError(() => {
            this.apiErrors.set(['Papel não encontrado ou indisponível.']);
            return of(null);
          }),
          finalize(() => this.loading.set(false)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((role) => this.role.set(role));
    }
  }

  protected save(body: LaborRoleUpsertRequest): void {
    this.saving.set(true);
    this.apiErrors.set([]);
    const request = this.id
      ? this.rateCard.updateLaborRole(this.id, body)
      : this.rateCard.createLaborRole(body);

    request
      .pipe(
        catchError((error: unknown) => {
          this.apiErrors.set([
            error instanceof HttpErrorResponse && error.status === 409
              ? 'Já existe papel equivalente ou conflito de estado. Revise nome e nível.'
              : 'Revise os campos obrigatórios e tente novamente.',
          ]);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((role) => {
        if (role) {
          void this.router.navigate(['/app/labor-roles', role.id]);
        }
      });
  }

  protected cancel(): void {
    void this.router.navigate(this.id ? ['/app/labor-roles', this.id] : ['/app/labor-roles']);
  }
}
