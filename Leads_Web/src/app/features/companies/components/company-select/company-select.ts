import { Component, forwardRef, inject, Input, OnInit, signal, computed } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { take } from 'rxjs';

import { CompaniesService } from '../../services/companies.service';
import type { CompanyDto } from '../../models/companies.models';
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
  selector: 'app-company-select',
  imports: [FormField, Listbox],
  templateUrl: './company-select.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CompanySelect),
      multi: true,
    },
  ],
})
export class CompanySelect implements ControlValueAccessor, OnInit {
  private readonly companies = inject(CompaniesService);

  @Input() id = 'company-select';
  @Input() label = 'Empresa';
  @Input() emptyLabel = 'Selecione uma empresa';

  protected readonly options = signal<readonly CompanyDto[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.loading() ? 'Carregando empresas...' : this.emptyLabel },
    ...this.options().map((company) => ({
      value: company.id ?? '',
      label: company.name ?? '',
      description: company.tradeName || undefined,
    })),
  ]);
  protected readonly loading = signal(true);
  protected readonly value = signal('');
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.companies
      .search({ page: 1, pageSize: 100, sortBy: 'name', sortDir: 'asc', isArchived: false })
      .pipe(take(1))
      .subscribe((page) => {
        this.options.set(page.items ?? []);
        this.loading.set(false);
        this.ensureSelectedOption();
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
    if (!value || this.loading() || this.options().some((item) => item.id === value)) {
      return;
    }

    this.companies
      .getById(value)
      .pipe(take(1))
      .subscribe({
        next: (company) => this.options.update((items) => [company, ...items]),
        error: () => undefined,
      });
  }
}
