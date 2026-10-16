import { Component, forwardRef, inject, Input, OnInit, signal, computed } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { take } from 'rxjs';

import type { PricingTemplateDto } from '../../models/pricing-templates.models';
import { PricingTemplatesService } from '../../services/pricing-templates.service';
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
  selector: 'app-pricing-template-select',
  imports: [FormField, Listbox],
  templateUrl: './pricing-template-select.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => PricingTemplateSelect),
      multi: true,
    },
  ],
})
export class PricingTemplateSelect implements ControlValueAccessor, OnInit {
  private readonly templates = inject(PricingTemplatesService);

  @Input() id = 'pricing-template-select';
  @Input() label = 'Template de preço';
  @Input() emptyLabel = 'Selecione um template';
  @Input() activeOnly = true;

  protected readonly options = signal<readonly PricingTemplateDto[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.loading() ? 'Carregando templates...' : this.emptyLabel },
    ...this.options().map((template) => ({
      value: template.id ?? '',
      label: template.name ?? '',
      description: template.currency || 'BRL',
    })),
  ]);
  protected readonly loading = signal(true);
  protected value = '';
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.templates
      .search({
        page: 1,
        pageSize: 100,
        isActive: this.activeOnly ? true : null,
      })
      .pipe(take(1))
      .subscribe((page) => {
        this.options.set(page.items ?? []);
        this.loading.set(false);
      });
  }

  writeValue(value: string | null): void {
    this.value = value ?? '';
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
    this.value = value;
    this.onChange(value);
  }

  protected blur(): void {
    this.onTouched();
  }
}
