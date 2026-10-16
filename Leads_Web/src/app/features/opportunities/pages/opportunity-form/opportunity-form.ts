import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, distinctUntilChanged, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { ToastService } from '@core/services/toast.service';
import { CompanySelect } from '@features/companies/components/company-select/company-select';
import { ContactSelect } from '@features/contacts/components/contact-select/contact-select';
import { ContactsService } from '@features/contacts/services/contacts.service';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { MoneyInput } from '@shared/ui/money-input/money-input';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { EntityTabs, type EntityTabItem } from '@shared/ui/entity-tabs/entity-tabs';

import { OpportunityStakeholdersEditor } from '../../components/opportunity-stakeholders-editor/opportunity-stakeholders-editor';
import { OpportunityTermsEditor } from '../../components/opportunity-terms-editor/opportunity-terms-editor';
import { OpportunityStageSelect } from '../../components/opportunity-stage-select/opportunity-stage-select';
import { OpportunityCategorySelect } from '../../components/opportunity-category-select/opportunity-category-select';

import {
  createOpportunityForm,
  toOpportunityRequest,
  toPercent,
} from '../../forms/opportunity-form';
import { OpportunitiesService } from '../../services/opportunities.service';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

@Component({
  selector: 'app-opportunity-form-page',
  imports: [CompanySelect, ContactSelect, DateField, EntityTabs, ErrorState, FormErrorSummary, FormField, LoadingState, MoneyInput, OpportunityCategorySelect, OpportunityStageSelect, OpportunityStakeholdersEditor, OpportunityTermsEditor, OwnerSelect, PageHeader, ReactiveFormsModule, RouterLink, SelectField, TextField],
  templateUrl: './opportunity-form.html',
  styleUrl: './opportunity-form.scss',
})
export class OpportunityFormPage {
  private readonly opportunities = inject(OpportunitiesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  private readonly errorMapper = inject(FormErrorMapper);
  protected readonly auth = inject(AuthService);
  private readonly contacts = inject(ContactsService);
  private syncingRelationship = false;

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);

  /**
   * As seções do formulário.
   *
   * Um negócio com termos e envolvidos não cabe numa página só sem virar um paredão. As
   * seções são abas do mesmo formulário — o `FormGroup` continua vivo entre elas, então
   * alternar não perde o que já foi digitado.
   */
  protected readonly sections: readonly EntityTabItem[] = [
    { id: 'context', label: 'Contexto' },
    { id: 'people', label: 'Envolvidos' },
    { id: 'pipeline', label: 'Pipeline e fechamento' },
    { id: 'value', label: 'Composição de valor' },
  ];

  protected readonly activeSection = signal<string>('context');

  /** Editar termos e envolvidos é a mesma permissão de editar o negócio. */
  protected readonly editableOpportunity = computed(() => this.auth.can('opportunities.write'));

  protected readonly form = createOpportunityForm();

  constructor() {
    this.bindCompanyContactRelationship();

    if (!this.id) {
      this.form.patchValue({
        companyId: this.route.snapshot.queryParamMap.get('companyId') ?? '',
        primaryContactId: this.route.snapshot.queryParamMap.get('contactId') ?? '',
        stageId: this.route.snapshot.queryParamMap.get('stageId') ?? '',
        ownerUserId: this.auth.can('users.read') ? '' : (this.auth.user()?.id ?? ''),
      });
      this.syncCompanyFromContact(this.form.controls.primaryContactId.value);
      return;
    }

    this.opportunities
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar a oportunidade.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((opportunity) => {
        if (opportunity) {
          this.form.patchValue({
            title: opportunity.title ?? '',
            companyId: opportunity.companyId ?? '',
            primaryContactId: opportunity.primaryContactId ?? '',
            stageId: opportunity.stageId ?? '',
            ownerUserId: opportunity.ownerUserId ?? '',
            categoryId: opportunity.categoryId ?? '',
            expectedValue: opportunity.expectedValue ?? null,
            revenueRecurrence: opportunity.revenueRecurrence ?? 'OneTime',
            probability: toPercent(opportunity.probability),
            expectedCloseDate: opportunity.expectedCloseDate
              ? opportunity.expectedCloseDate.substring(0, 10)
              : '',
            rowVersion: opportunity.rowVersion ?? '',
          });
        }
      });
  }

  private bindCompanyContactRelationship(): void {
    this.form.controls.companyId.valueChanges
      .pipe(distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((companyId) => {
        if (this.syncingRelationship) return;
        const contactId = this.form.controls.primaryContactId.value;
        if (!contactId) return;

        this.contacts
          .getById(contactId)
          .pipe(
            catchError(() => of(null)),
            takeUntilDestroyed(this.destroyRef),
          )
          .subscribe((contact) => {
            if (contact && contact.companyId === companyId) return;
            this.form.controls.primaryContactId.setValue('');
          });
      });

    this.form.controls.primaryContactId.valueChanges
      .pipe(distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((contactId) => this.syncCompanyFromContact(contactId));
  }

  private syncCompanyFromContact(contactId: string): void {
    if (!contactId || this.syncingRelationship) return;

    this.contacts
      .getById(contactId)
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((contact) => {
        if (!contact?.companyId || contact.companyId === this.form.controls.companyId.value) return;
        this.syncingRelationship = true;
        this.form.controls.companyId.setValue(contact.companyId);
        this.syncingRelationship = false;
      });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formErrors.set(this.localSummaryErrors());
      return;
    }

    const value = this.form.getRawValue();
    const request = toOpportunityRequest(value);

    this.saving.set(true);
    this.formErrors.set([]);
    const save$ = this.id
      ? this.opportunities.update(this.id, request)
      : this.opportunities.create(request);
    save$
      .pipe(
        catchError((error: unknown) => {
          const general = this.errorMapper.applyApiError(this.form, error);
          this.formErrors.set([general || 'Revise os campos destacados.']);
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((opportunity) => {
        if (opportunity?.id) {
          this.toasts.success('Oportunidade salva', 'A oportunidade foi salva no pipeline.');
          void this.router.navigate(['/app/opportunities', opportunity.id]);
        }
      });
  }

  /** Recorrencia do valor esperado: vocabulario fixo do dominio, tipado uma vez. */
  protected readonly recurrenceOptions: readonly SelectOption[] = [
    { value: 'OneTime', label: 'Valor único' },
    { value: 'Daily', label: 'Diário' },
    { value: 'Weekly', label: 'Semanal' },
    { value: 'Monthly', label: 'Mensal' },
    { value: 'Quarterly', label: 'Trimestral' },
    { value: 'SemiAnnual', label: 'Semestral' },
    { value: 'Annual', label: 'Anual' },
  ];

  protected fieldError(controlName: keyof typeof this.form.controls): string | null {
    const control = this.form.controls[controlName];
    if (!control.touched && !control.dirty) return null;
    return (
      this.errorMapper.getApiError(control) ??
      this.localError(control, {
        required: 'Campo obrigatório.',
        min: 'Valor mínimo inválido.',
        max: 'Valor máximo inválido.',
      })
    );
  }

  protected selectSection(section: string): void {
    this.activeSection.set(section);
  }

  protected clampProbability(): void {
    const control = this.form.controls.probability;
    const value = control.value;
    if (value === null || value === undefined) return;
    const clamped = Math.min(100, Math.max(0, Number(value)));
    if (Number.isFinite(clamped) && clamped !== value) {
      control.setValue(clamped);
    }
  }

  private localSummaryErrors(): readonly string[] {
    const errors: string[] = [];
    if (this.form.controls.title.invalid) errors.push('Informe o título da oportunidade.');
    if (this.form.controls.companyId.invalid) errors.push('Selecione a empresa.');
    if (this.form.controls.stageId.invalid) errors.push('Selecione a etapa.');
    if (this.form.controls.probability.invalid)
      errors.push('Probabilidade deve estar entre 0 e 100.');
    return errors.length ? errors : ['Revise os campos destacados.'];
  }

  private localError(control: AbstractControl, messages: Record<string, string>): string | null {
    const key = Object.keys(messages).find((errorKey) => control.hasError(errorKey));
    return key ? messages[key] : null;
  }
}
