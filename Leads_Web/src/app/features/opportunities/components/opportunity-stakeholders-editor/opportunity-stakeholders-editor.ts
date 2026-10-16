import { Component, DestroyRef, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type { OpportunityStakeholder, OpportunityStakeholderRole } from '@core/api/generated';
import { ToastService } from '@core/services/toast.service';
import { ContactSelect } from '@features/contacts/components/contact-select/contact-select';
import { EmptyState } from '@shared/ui/states/empty-state';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

import { OpportunitiesService } from '../../services/opportunities.service';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';

const ROLE_LABELS: Record<OpportunityStakeholderRole, string> = {
  DecisionMaker: 'Quem assina',
  Sponsor: 'Patrocinador',
  Influencer: 'Influenciador',
  Technical: 'Avaliação técnica',
  User: 'Quem vai usar',
  Procurement: 'Compras / jurídico',
  Other: 'Outro',
};

/**
 * Quem participa do negócio, e como.
 *
 * O papel é do negócio, não da pessoa: o mesmo diretor é patrocinador de um projeto e apenas
 * influenciador de outro. O cargo dela continua no cadastro do contato.
 *
 * Trocar o interlocutor principal é uma operação só do lado do servidor — aqui basta marcar
 * quem passa a ser, e o anterior é rebaixado junto.
 */
@Component({
  selector: 'app-opportunity-stakeholders-editor',
  imports: [ContactSelect, EmptyState, ReactiveFormsModule, RouterLink, SelectField, StatusPill],
  templateUrl: './opportunity-stakeholders-editor.html',
  styleUrl: './opportunity-stakeholders-editor.scss',
})
export class OpportunityStakeholdersEditor {
  private readonly opportunities = inject(OpportunitiesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly opportunityId = input.required<string>();
  readonly companyId = input<string>('');
  /** Se a tela pode escrever. Decidido pela capability da ação, e não por papel. */
  readonly editable = input(false);

  protected readonly stakeholders = signal<readonly OpportunityStakeholder[]>([]);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly formOpen = signal(false);
  protected readonly formError = signal('');

  protected readonly roleOptions = Object.entries(ROLE_LABELS) as [
    OpportunityStakeholderRole,
    string,
  ][];

  protected readonly roleSelectOptions: readonly SelectOption[] = this.roleOptions.map(
    ([value, label]) => ({ value, label }),
  );

  protected readonly form = new FormGroup({
    contactId: new FormControl('', { nonNullable: true }),
    role: new FormControl<OpportunityStakeholderRole>('DecisionMaker', { nonNullable: true }),
    isPrimary: new FormControl(false, { nonNullable: true }),
    notes: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    queueMicrotask(() => this.reload());
  }

  protected reload(): void {
    const id = this.opportunityId();
    if (!id) return;

    this.loading.set(true);
    this.opportunities
      .stakeholders(id)
      .pipe(
        catchError(() => of([] as readonly OpportunityStakeholder[])),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((stakeholders) => this.stakeholders.set(stakeholders));
  }

  protected roleLabel(role: OpportunityStakeholderRole | undefined): string {
    return role ? ROLE_LABELS[role] : '—';
  }

  protected startAdd(): void {
    this.formError.set('');
    this.form.reset({ contactId: '', role: 'DecisionMaker', isPrimary: false, notes: '' });
    this.formOpen.set(true);
  }

  protected cancel(): void {
    this.formOpen.set(false);
    this.formError.set('');
  }

  protected add(): void {
    const value = this.form.getRawValue();
    if (!value.contactId) {
      this.formError.set('Escolha a pessoa que participa do negócio.');
      return;
    }

    this.saving.set(true);
    this.opportunities
      .addStakeholder(this.opportunityId(), {
        contactId: value.contactId,
        role: value.role,
        isPrimary: value.isPrimary,
        notes: value.notes.trim() || null,
      })
      .pipe(
        catchError(() => {
          // A pessoa precisa ser da empresa do negócio, e não pode entrar duas vezes: o
          // servidor recusa, e a mensagem explica em vez de repetir "erro".
          this.formError.set(
            'Não foi possível adicionar. A pessoa precisa ser da empresa do negócio e ainda não participar dele.',
          );
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((stakeholder) => {
        if (!stakeholder) return;
        this.formOpen.set(false);
        this.toasts.success('Envolvido adicionado', 'A pessoa passou a participar do negócio.');
        this.reload();
      });
  }

  /** Promover é uma operação só: o servidor rebaixa o anterior na mesma transação. */
  protected makePrimary(stakeholder: OpportunityStakeholder): void {
    if (!stakeholder.id || stakeholder.isPrimary) return;

    this.opportunities
      .updateStakeholder(this.opportunityId(), stakeholder.id, {
        contactId: stakeholder.contactId ?? '',
        role: stakeholder.role ?? 'DecisionMaker',
        isPrimary: true,
        notes: stakeholder.notes ?? null,
      })
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível definir', 'Tente novamente.');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((updated) => {
        if (!updated) return;
        this.toasts.success('Interlocutor principal atualizado', 'A troca já vale para o negócio.');
        this.reload();
      });
  }

  protected remove(stakeholder: OpportunityStakeholder): void {
    if (!stakeholder.id) return;

    this.opportunities
      .removeStakeholder(this.opportunityId(), stakeholder.id)
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível remover', 'Tente novamente.');
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.reload());
  }
}
