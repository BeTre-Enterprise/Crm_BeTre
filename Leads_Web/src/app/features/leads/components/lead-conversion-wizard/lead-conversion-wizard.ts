import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import type {
  DuplicateCandidateDto,
  LeadAdminDetails,
  LeadConversionResult,
  LeadConvertRequest,
} from '@core/api/generated';
import { CompanySelect } from '@features/companies/components/company-select/company-select';
import { ContactSelect } from '@features/contacts/components/contact-select/contact-select';
import { OpportunityCategorySelect } from '@features/opportunities/components/opportunity-category-select/opportunity-category-select';
import { OpportunityStageSelect } from '@features/opportunities/components/opportunity-stage-select/opportunity-stage-select';
import {
  dedupeBlocks,
  dedupeConfidenceLabel,
  dedupeSignalLabels,
} from '@shared/dedupe/models/dedupe.models';
import { CheckboxField } from '@shared/ui/forms/checkbox-field/checkbox-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

import { LeadsService } from '../../services/leads.service';
import { DateField } from '@shared/ui/forms/date-field/date-field';

export type ConversionStep = 'company' | 'contact' | 'opportunity' | 'review';

export const CONVERSION_STEPS: readonly ConversionStep[] = [
  'company',
  'contact',
  'opportunity',
  'review',
];

/** Vincular a um registro existente ou criar um novo. Não há terceira opção, e nenhuma é padrão silencioso. */
type LinkChoice = 'link' | 'create';

/**
 * A conversão de um lead, em passos curtos.
 *
 * O fluxo anterior mandava a pessoa entender a modelagem: preencher empresa, contato e
 * oportunidade de uma vez, sem dizer o que existia no CRM. Quem não lembrava de procurar a
 * empresa antes criava a segunda — e o CRM ficava com duas contas do mesmo cliente, cada
 * uma com metade do histórico.
 *
 * Aqui as sugestões chegam antes da decisão, e a decisão é explícita: vincular ou criar.
 * Quando a identidade é forte (mesmo CNPJ, mesmo e-mail na empresa), criar deixa de ser uma
 * opção — não é escolha, é o mesmo registro. Quando é apenas provável, criar continua
 * possível, mas exige escolher: a sugestão não some sozinha por inação.
 */
@Component({
  selector: 'app-lead-conversion-wizard',
  imports: [CheckboxField, CompanySelect, ContactSelect, DateField, OpportunityCategorySelect, OpportunityStageSelect, OverlayHost, OwnerSelect, ReactiveFormsModule, RouterLink, TextField],
  templateUrl: './lead-conversion-wizard.html',
  styleUrl: './lead-conversion-wizard.scss',
})
export class LeadConversionWizard {
  private readonly leads = inject(LeadsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly open = input(false);
  readonly lead = input<LeadAdminDetails | null>(null);

  readonly closed = output<void>();
  readonly converted = output<LeadConversionResult>();

  protected readonly step = signal<ConversionStep>('company');
  protected readonly steps = CONVERSION_STEPS;
  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly result = signal<LeadConversionResult | null>(null);
  protected readonly loadingSuggestions = signal(false);
  protected readonly companyCandidates = signal<readonly DuplicateCandidateDto[]>([]);
  protected readonly contactCandidates = signal<readonly DuplicateCandidateDto[]>([]);

  /**
   * Um único formulário para os quatro passos.
   *
   * Voltar não pode custar o que já foi preenchido: o passo é uma decisão de exibição, não
   * um recomeço. Formulário por passo obrigaria a copiar estado entre eles, e a primeira
   * cópia esquecida é um campo que some ao voltar.
   */
  protected readonly form = new FormGroup({
    ownerUserId: new FormControl('', { nonNullable: true }),

    companyChoice: new FormControl<LinkChoice>('create', { nonNullable: true }),
    companyId: new FormControl('', { nonNullable: true }),
    companyName: new FormControl('', { nonNullable: true }),

    contactChoice: new FormControl<LinkChoice>('create', { nonNullable: true }),
    contactId: new FormControl('', { nonNullable: true }),
    contactName: new FormControl('', { nonNullable: true }),
    contactEmail: new FormControl('', { nonNullable: true, validators: [Validators.email] }),

    createOpportunity: new FormControl(true, { nonNullable: true }),
    opportunityTitle: new FormControl('', { nonNullable: true }),
    stageId: new FormControl('', { nonNullable: true }),
    categoryId: new FormControl('', { nonNullable: true }),
    expectedValue: new FormControl<number | null>(null),
    probability: new FormControl<number | null>(null, [Validators.min(0), Validators.max(100)]),
    expectedCloseDate: new FormControl('', { nonNullable: true }),
  });

  /**
   * O formulário, como sinal.
   *
   * A aplicação roda sem zone: mudar um `FormControl` não avisa ninguém, e um botão cujo
   * estado depende do que foi digitado ficaria congelado até outra coisa disparar detecção
   * de mudanças. Quem digitou o nome da empresa veria "Continuar" desabilitado sem motivo.
   */
  private readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  protected readonly companyChoice = computed<LinkChoice>(() => {
    this.formValue();
    return this.form.controls.companyChoice.value;
  });

  protected readonly contactChoice = computed<LinkChoice>(() => {
    this.formValue();
    return this.form.controls.contactChoice.value;
  });

  /** A empresa escolhida filtra os contatos oferecidos: contato de outra conta não serve. */
  protected readonly companyId = computed(() => {
    this.formValue();
    return this.form.controls.companyId.value;
  });

  protected readonly createOpportunity = computed(() => {
    this.formValue();
    return this.form.controls.createOpportunity.value;
  });

  /** Identidade forte entre os candidatos: criar deixa de ser uma opção legítima. */
  protected readonly companyBlocked = computed(() =>
    this.companyCandidates().some((candidate) => dedupeBlocks(candidate.recommendedAction)),
  );

  protected readonly contactBlocked = computed(() =>
    this.contactCandidates().some((candidate) => dedupeBlocks(candidate.recommendedAction)),
  );

  protected readonly stepIndex = computed(() => this.steps.indexOf(this.step()) + 1);

  constructor() {
    // O passo 2 depende da empresa escolhida: trocar a empresa depois de escolher um
    // contato deixaria um contato de outra conta pendurado na conversão.
    this.form.controls.companyId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.form.controls.contactId.setValue('', { emitEvent: false }));
  }

  /** Chamado pela tela ao abrir: prepara o formulário com o que o lead já sabe. */
  start(lead: LeadAdminDetails | null): void {
    this.step.set('company');
    this.errorMessage.set('');
    this.result.set(null);
    this.companyCandidates.set([]);
    this.contactCandidates.set([]);

    this.form.reset({
      ownerUserId: lead?.ownerUserId ?? '',
      companyChoice: 'create',
      companyId: '',
      companyName: lead?.company || lead?.name || '',
      contactChoice: 'create',
      contactId: '',
      contactName: lead?.name ?? '',
      contactEmail: lead?.email ?? '',
      createOpportunity: true,
      opportunityTitle: this.defaultTitle(lead),
      stageId: '',
      categoryId: '',
      expectedValue: null,
      probability: null,
      expectedCloseDate: '',
    });

    if (lead?.id) {
      this.loadSuggestions(lead.id);
    }
  }

  protected next(): void {
    if (!this.canAdvance()) return;

    const index = this.steps.indexOf(this.step());
    let target = this.steps[Math.min(index + 1, this.steps.length - 1)];

    // Sem oportunidade não há passo de oportunidade: mostrar um passo vazio para a pessoa
    // atravessar é pedir um clique que não decide nada.
    if (target === 'opportunity' && !this.form.controls.createOpportunity.value) {
      target = 'review';
    }

    this.step.set(target);
  }

  protected previous(): void {
    const index = this.steps.indexOf(this.step());
    let target = this.steps[Math.max(index - 1, 0)];

    if (target === 'opportunity' && !this.form.controls.createOpportunity.value) {
      target = 'contact';
    }

    this.step.set(target);
  }

  /**
   * O que impede seguir, dito em texto.
   *
   * Botão desabilitado sem explicação transfere para a pessoa a tarefa de adivinhar o que
   * falta — e a adivinhação mais comum é que o sistema quebrou.
   */
  protected readonly blockingReason = computed<string>(() => {
    // `formValue()` é a dependência: sem ela o cálculo congelaria no primeiro valor.
    this.formValue();
    const value = this.form.getRawValue();

    if (this.step() === 'company') {
      if (value.companyChoice === 'link' && !value.companyId) {
        return 'Escolha a empresa que receberá este lead.';
      }

      if (value.companyChoice === 'create' && this.companyBlocked()) {
        return 'Uma empresa com a mesma identidade já existe. Vincule a ela em vez de criar outra.';
      }

      if (value.companyChoice === 'create' && !value.companyName.trim()) {
        return 'Informe o nome da nova empresa.';
      }
    }

    if (this.step() === 'contact') {
      if (value.contactChoice === 'link' && !value.contactId) {
        return 'Escolha o contato que receberá este lead.';
      }

      if (value.contactChoice === 'create' && this.contactBlocked()) {
        return 'Um contato com a mesma identidade já existe nesta empresa. Vincule a ele.';
      }

      if (value.contactChoice === 'create' && !value.contactName.trim()) {
        return 'Informe o nome do novo contato.';
      }
    }

    if (this.step() === 'opportunity' && value.createOpportunity && !value.opportunityTitle.trim()) {
      return 'Dê um título à oportunidade — é como ela vai aparecer no funil.';
    }

    return '';
  });

  protected readonly canAdvance = computed(() => !this.blockingReason());

  protected chooseCompany(choice: LinkChoice): void {
    this.form.controls.companyChoice.setValue(choice);
  }

  protected chooseContact(choice: LinkChoice): void {
    this.form.controls.contactChoice.setValue(choice);
  }

  /** Vincular direto ao candidato sugerido, sem procurá-lo de novo na lista inteira. */
  protected linkCompanyCandidate(candidate: DuplicateCandidateDto): void {
    this.form.controls.companyChoice.setValue('link');
    this.form.controls.companyId.setValue(candidate.id);
  }

  protected linkContactCandidate(candidate: DuplicateCandidateDto): void {
    this.form.controls.contactChoice.setValue('link');
    this.form.controls.contactId.setValue(candidate.id);
  }

  protected candidateSignals(candidate: DuplicateCandidateDto): readonly string[] {
    return dedupeSignalLabels(candidate);
  }

  protected candidateConfidence(candidate: DuplicateCandidateDto): string {
    return dedupeConfidenceLabel(candidate.confidence);
  }

  protected candidateBlocks(candidate: DuplicateCandidateDto): boolean {
    return dedupeBlocks(candidate.recommendedAction);
  }

  /** O resumo da revisão: o que será criado e o que será vinculado, nome por nome. */
  protected readonly plan = computed<readonly { readonly label: string; readonly action: string }[]>(() => {
    this.formValue();
    const value = this.form.getRawValue();
    const rows: { label: string; action: string }[] = [];

    rows.push({
      label: 'Empresa',
      action:
        value.companyChoice === 'link'
          ? `Vincular à empresa já cadastrada${this.companyCandidateLabel(value.companyId)}`
          : `Criar "${value.companyName.trim()}"`,
    });

    rows.push({
      label: 'Contato',
      action:
        value.contactChoice === 'link'
          ? `Vincular ao contato já cadastrado${this.contactCandidateLabel(value.contactId)}`
          : `Criar "${value.contactName.trim()}"`,
    });

    rows.push({
      label: 'Oportunidade',
      action: value.createOpportunity
        ? `Criar "${value.opportunityTitle.trim()}"`
        : 'Não criar — o lead fica convertido e rastreável, sem entrar no funil',
    });

    return rows;
  });

  protected submit(): void {
    if (this.submitting()) return;

    const blocked = this.blockingReason();
    if (blocked) {
      this.errorMessage.set(blocked);
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set('');

    const lead = this.lead();
    if (!lead?.id) return;

    this.leads
      .convert(lead.id, this.buildRequest())
      .pipe(
        catchError((error: unknown) => {
          // A conversão é transacional no backend: ou tudo foi criado, ou nada foi. A tela
          // precisa dizer isso — deixá-la com cara de conversão parcial faria a pessoa
          // procurar registros que não existem.
          this.errorMessage.set(
            this.readErrorMessage(error) ||
              'A conversão não foi concluída. Nenhum registro foi criado; revise os dados e tente de novo.',
          );
          return of(null);
        }),
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) return;

        this.result.set(result);
        this.converted.emit(result);
      });
  }

  protected close(): void {
    this.closed.emit();
  }

  private buildRequest(): LeadConvertRequest {
    const value = this.form.getRawValue();
    const createOpportunity = value.createOpportunity;

    return {
      ownerUserId: value.ownerUserId || null,
      company:
        value.companyChoice === 'link'
          ? { companyId: value.companyId, name: null }
          : { companyId: null, name: value.companyName.trim() },
      contact:
        value.contactChoice === 'link'
          ? { contactId: value.contactId, name: null, email: null }
          : {
              contactId: null,
              name: value.contactName.trim(),
              email: value.contactEmail.trim() || null,
            },
      createOpportunity,

      // A API recusa termos de uma oportunidade que não será criada — mandar assim mesmo
      // descartaria em silêncio dados que alguém digitou de propósito.
      opportunity: createOpportunity
        ? {
            title: value.opportunityTitle.trim(),
            stageId: value.stageId || null,
            categoryId: value.categoryId || null,
            expectedValue: value.expectedValue,
            probability: this.fromPercent(value.probability),
            expectedCloseDate: value.expectedCloseDate || null,
          }
        : null,
    };
  }

  private loadSuggestions(leadId: string): void {
    this.loadingSuggestions.set(true);

    this.leads
      .conversionSuggestions(leadId)
      .pipe(
        catchError(() => of(null)),
        finalize(() => this.loadingSuggestions.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((suggestions) => {
        if (!suggestions) return;

        this.companyCandidates.set(suggestions.companies);
        this.contactCandidates.set(suggestions.contacts);

        // Identidade forte não é sugestão, é constatação: já abre vinculando, porque a
        // alternativa seria oferecer um caminho que a API recusaria no fim.
        const blocking = suggestions.companies.find((candidate) =>
          dedupeBlocks(candidate.recommendedAction),
        );

        if (blocking) {
          this.linkCompanyCandidate(blocking);
        }
      });
  }

  private companyCandidateLabel(companyId: string): string {
    const found = this.companyCandidates().find((candidate) => candidate.id === companyId);
    return found ? ` (${found.displayName})` : '';
  }

  private contactCandidateLabel(contactId: string): string {
    const found = this.contactCandidates().find((candidate) => candidate.id === contactId);
    return found ? ` (${found.displayName})` : '';
  }

  private defaultTitle(lead: LeadAdminDetails | null): string {
    if (!lead) return '';

    return lead.service
      ? `${lead.service} - ${lead.company || lead.name}`
      : `Oportunidade - ${lead.name}`;
  }

  private fromPercent(value: number | null | undefined): number | null {
    return value === null || value === undefined ? null : Number(value) / 100;
  }

  private readErrorMessage(error: unknown): string {
    const body = (error as { error?: { message?: string } } | null)?.error;
    return typeof body?.message === 'string' ? body.message : '';
  }
}
