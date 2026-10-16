import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of, switchMap } from 'rxjs';

import { PageHeader } from '@shared/ui/page-header/page-header';

import { RateCardForm } from '../../components/rate-card-form/rate-card-form';
import type { RateCardRateDto, RateCardUpsertRequest } from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';

@Component({
  selector: 'app-rate-card-form-page',
  imports: [PageHeader, RateCardForm],
  templateUrl: './rate-card-form-page.html',
  styleUrl: './rate-card-form-page.scss',
})
export class RateCardFormPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly rateCard = inject(RateCardService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly rate = signal<RateCardRateDto | null>(null);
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
          switchMap((id) => this.rateCard.getRate(id)),
          catchError(() => {
            this.apiErrors.set(['Preço não encontrado ou indisponível.']);
            return of(null);
          }),
          finalize(() => this.loading.set(false)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((rate) => this.rate.set(rate));
    }
  }

  protected save(body: RateCardUpsertRequest): void {
    this.saving.set(true);
    this.apiErrors.set([]);
    const request = this.id
      ? this.rateCard.updateRate(this.id, body)
      : this.rateCard.createRate(body);

    request
      .pipe(
        catchError((error: unknown) => {
          this.apiErrors.set([this.toApiError(error)]);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((rate) => {
        if (rate) {
          void this.router.navigate(['/app/rate-card', rate.id]);
        }
      });
  }

  protected cancel(): void {
    void this.router.navigate(this.id ? ['/app/rate-card', this.id] : ['/app/rate-card']);
  }

  private toApiError(error: unknown): string {
    if (error instanceof HttpErrorResponse && error.status === 409) {
      return 'Existe conflito de vigência ou preço duplicado para este papel/moeda. Ajuste o período antes de salvar.';
    }

    if (error instanceof HttpErrorResponse && error.status === 400) {
      return 'Revise valor, moeda e período de vigência. A data final deve ser maior ou igual à inicial.';
    }

    return 'Não foi possível salvar o preço. Tente novamente em instantes.';
  }
}
