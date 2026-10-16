import { Component, forwardRef, inject, Input, OnInit, signal, computed } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { take } from 'rxjs';

import type { LeadAdminListItem } from '@core/api/generated';
import { LeadsService } from '@features/leads/services/leads.service';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import type { SelectOption } from '@shared/ui/forms/select-option';
import { Listbox } from '@shared/ui/forms/listbox/listbox';

@Component({
  /*
   * O `id` pertence ao CONTROLE, nao ao elemento do componente.
   *
   * As telas escrevem `<app-...-select id="convert-stage-id">`, o Angular deixa esse atributo no
   * host, e o componente repassa o mesmo id ao gatilho do Listbox la dentro: dois elementos com
   * o mesmo id no documento. Isso quebra `label[for]` (o rotulo pode apontar para a caixa
   * externa, que nao e focavel), quebra `aria-describedby` e, na pratica, ja quebrou o E2E, que
   * encontrou dois elementos para um seletor de id.
   *
   * Zerar o atributo no host resolve na raiz e mantem a API das telas intacta.
   */
  host: { '[attr.id]': 'null' },
  selector: 'app-lead-select',
  imports: [FormField, Listbox],
  templateUrl: './lead-select.html',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => LeadSelect), multi: true },
  ],
})
export class LeadSelect implements ControlValueAccessor, OnInit {
  private readonly leads = inject(LeadsService);

  @Input() id = 'lead-select';
  @Input() label = 'Lead';
  @Input() emptyLabel = 'Selecione um lead';

  protected readonly options = signal<readonly LeadAdminListItem[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.emptyLabel },
    ...this.options().map((lead) => ({
      value: lead.id ?? '',
      label: lead.name || lead.email || lead.id || '',
    })),
  ]);
  protected readonly loading = signal(true);
  protected readonly value = signal('');
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.leads
      .search({ page: 1, pageSize: 100, sortBy: 'createdAt', sortDir: 'desc' })
      .pipe(take(1))
      .subscribe((page) => {
        this.options.set(page.items ?? []);
        this.ensureSelectedOption();
        this.loading.set(false);
      });
  }

  writeValue(value: string | null): void {
    this.value.set(value ?? '');
    this.ensureSelectedOption();
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  protected change(value: string): void {
    this.value.set(value);
    this.onChange(value);
  }

  protected blur(): void {
    this.onTouched();
  }

  private ensureSelectedOption(): void {
    const value = this.value();
    if (!value || this.options().some((lead) => lead.id === value)) return;

    this.leads
      .getById(value, false)
      .pipe(take(1))
      .subscribe({
        next: (lead) => {
          if (!lead.id || this.options().some((option) => option.id === lead.id)) return;
          this.options.update((options) => [
            {
              id: lead.id,
              name: lead.name,
              email: lead.email,
              company: lead.company,
              createdAt: lead.createdAt,
              ownerUserId: lead.ownerUserId,
              phone: lead.phone,
              service: lead.service,
              source: lead.source,
              status: lead.status,
              updatedAt: lead.updatedAt,
            },
            ...options,
          ]);
        },
        error: () => undefined,
      });
  }
}
