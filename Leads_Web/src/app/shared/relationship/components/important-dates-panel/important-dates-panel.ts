import { Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import type { ImportantDateDto, ImportantDateType } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { SelectField } from '@shared/ui/forms/select-field/select-field';
import type { SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import {
  IMPORTANT_DATE_TYPE_LABEL,
  MONTHS,
  daysInMonth,
  formatDayMonth,
} from '../../models/relationship.labels';
import { RelationshipService } from '../../services/relationship.service';

export type ImportantDateOwner = 'Contact' | 'Company';

/**
 * As datas que fazem sentido lembrar.
 *
 * O ano é opcional e o formulário diz isso na cara: cumprimentar alguém no aniversário
 * precisa de dia e mês, e a idade da pessoa não entra na conta. Pedir o ano "porque o
 * campo existe" é coletar dado pessoal sem finalidade.
 *
 * Datas desativadas continuam legíveis atrás de um botão, e não somem: quem desativou
 * precisa conseguir conferir o que desativou, e a data que deixou de valer ainda explica
 * por que ninguém mandou nada no mês passado.
 */
@Component({
  selector: 'app-important-dates-panel',
  imports: [EmptyState, ErrorState, LoadingState, ReactiveFormsModule, SelectField, TextField],
  templateUrl: './important-dates-panel.html',
  styleUrl: './important-dates-panel.scss',
})
export class ImportantDatesPanel {
  readonly owner = input.required<ImportantDateOwner>();
  readonly ownerId = input.required<string>();

  private readonly relationship = inject(RelationshipService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  protected readonly auth = inject(AuthService);

  protected readonly dates = signal<readonly ImportantDateDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly showInactive = signal(false);
  protected readonly composerOpen = signal(false);

  protected readonly typeLabel = IMPORTANT_DATE_TYPE_LABEL;
  protected readonly months = MONTHS;

  // Dia e mês como texto porque o `<select>` do Design System devolve texto; converter na
  // submissão é uma linha, e evita um `valueChanges` traduzindo tipo a cada tecla.
  protected readonly form = this.fb.nonNullable.group({
    type: ['PersonBirthday' as ImportantDateType, Validators.required],
    day: ['1', Validators.required],
    month: ['1', Validators.required],
    // Sem `Validators.required`, e é o ponto do campo.
    year: [''],
    label: [''],
  });

  constructor() {
    // `effect`, e não o construtor: um `input()` só tem valor depois da construção, então
    // ler `ownerId()` aqui devolveria a string vazia e a lista carregaria vazia para sempre.
    let lastId = '';
    effect(() => {
      const id = this.ownerId();
      if (!id || id === lastId) return;
      lastId = id;
      this.load();
    });

    // Trocar de mês não pode deixar um 31 de fevereiro para trás no campo de dia.
    this.form.controls.month.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((month) => {
        this.selectedMonth.set(month);
        const max = daysInMonth(Number(month) || 1);
        if (Number(this.form.controls.day.value) > max) {
          this.form.controls.day.setValue(String(max));
        }
      });

    // Tipo de empresa não é oferecido para contato, e vice-versa: o formulário abre já no
    // tipo que faz sentido para o dono.
    effect(() => {
      const options = this.typeOptions();
      const current = this.form.controls.type.value;
      if (!options.some((option) => option.value === current)) {
        this.form.controls.type.setValue(options[0].value as ImportantDateType);
      }
    });
  }

  /** Tipos oferecidos: o que faz sentido para quem é dono da data. */
  protected readonly typeOptions = computed<readonly SelectOption[]>(() =>
    (this.owner() === 'Company'
      ? (['CompanyAnniversary', 'RelationshipStart', 'Other'] as const)
      : (['PersonBirthday', 'RelationshipStart', 'Other'] as const)
    ).map((type) => ({ value: type, label: IMPORTANT_DATE_TYPE_LABEL[type] })),
  );

  /** Espelha o mês escolhido no formulário, para recalcular os dias oferecidos. */
  protected readonly selectedMonth = signal('1');

  protected readonly monthOptions = computed<readonly SelectOption[]>(() =>
    MONTHS.map((month) => ({ value: String(month.value), label: month.label })),
  );

  /**
   * Os dias que existem no mês escolhido.
   *
   * Fevereiro vai até 29: quem nasceu em 29/02 existe, e recusar a data seria a tela
   * dizendo que a pessoa não faz aniversário. Qual dia vale nos anos comuns é conta do
   * servidor — a tela só não pode impedir o cadastro.
   */
  protected readonly dayOptions = computed<readonly SelectOption[]>(() => {
    const month = Number(this.selectedMonth());
    const total = daysInMonth(Number.isFinite(month) && month > 0 ? month : 1);
    return Array.from({ length: total }, (_, index) => ({
      value: String(index + 1),
      label: String(index + 1).padStart(2, '0'),
    }));
  });

  protected readonly active = computed(() => this.dates().filter((date) => date.isActive));
  protected readonly inactive = computed(() => this.dates().filter((date) => !date.isActive));

  /** `Other` é o único tipo que aceita um nome livre; nos demais seria um segundo nome. */
  protected readonly labelEnabled = computed(() => this.form.controls.type.value === 'Other');

  /**
   * Quem pode cadastrar uma data depende de quem é o dono — a API autoriza
   * `POST /contacts/.../important-dates` por `contacts.write` e o de empresa por
   * `companies.write`. Espelhar isso aqui evita oferecer um botão que volta 403.
   */
  protected readonly canRegisterDate = computed(() =>
    this.auth.can(this.owner() === 'Company' ? 'companies.write' : 'contacts.write'),
  );

  /**
   * Editar e desativar são autorizados por `contacts.write` nos dois casos: a rota
   * `/api/v1/important-dates/{id}` não diz de quem é a data. Repetir a regra da API aqui
   * é o que impede o botão de prometer o que o servidor recusa.
   */
  protected readonly canRetireDate = computed(() => this.auth.can('contacts.write'));

  protected formatDate(date: ImportantDateDto): string {
    const base = formatDayMonth(date.day, date.month);
    return date.year ? `${base} de ${date.year}` : base;
  }

  protected describe(date: ImportantDateDto): string {
    return date.type === 'Other' && date.label ? date.label : IMPORTANT_DATE_TYPE_LABEL[date.type];
  }

  protected toggleComposer(): void {
    this.composerOpen.update((open) => !open);
  }

  protected submit(): void {
    if (!this.canRegisterDate() || this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const yearText = String(raw.year ?? '').trim();
    const body = {
      type: raw.type,
      day: Number(raw.day),
      month: Number(raw.month),
      year: yearText ? Number(yearText) : null,
      label: raw.type === 'Other' ? raw.label.trim() || null : null,
      source: 'crm',
    };

    this.saving.set(true);
    const request =
      this.owner() === 'Company'
        ? this.relationship.addCompanyDate(this.ownerId(), body)
        : this.relationship.addContactDate(this.ownerId(), body);

    request
      .pipe(
        catchError(() => {
          this.toasts.error(
            'Não foi possível salvar a data',
            'Confira o dia e o mês e tente novamente.',
          );
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((created) => {
        if (!created) return;
        this.toasts.success('Data registrada', 'Ela passa a aparecer no relacionamento.');
        this.form.reset({ type: raw.type, day: '1', month: '1', year: '', label: '' });
        this.selectedMonth.set('1');
        this.composerOpen.set(false);
        this.load();
      });
  }

  protected deactivate(date: ImportantDateDto): void {
    if (!this.canRetireDate()) return;

    this.relationship
      .deactivateDate(date.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível desativar', 'Tente novamente em instantes.');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.load());
  }

  protected reactivate(date: ImportantDateDto): void {
    if (!this.canRetireDate()) return;

    this.relationship
      .reactivateDate(date.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível reativar', 'Tente novamente em instantes.');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.load());
  }

  protected load(): void {
    const id = this.ownerId();
    if (!id) return;

    this.loading.set(true);
    this.errorMessage.set('');

    const request =
      this.owner() === 'Company'
        ? this.relationship.companyDates(id)
        : this.relationship.contactDates(id);

    request
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar as datas.');
          return of<ImportantDateDto[]>([]);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((dates) => this.dates.set(dates));
  }
}
