import { Component, DestroyRef, forwardRef, inject, Input, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';

import type { OpportunityCategoryDto } from '../../models/opportunities.models';
import { OpportunitiesService } from '../../services/opportunities.service';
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
  selector: 'app-opportunity-category-select',
  imports: [FormField, FormsModule, Listbox],
  templateUrl: './opportunity-category-select.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => OpportunityCategorySelect),
      multi: true,
    },
  ],
})
export class OpportunityCategorySelect implements ControlValueAccessor {
  private readonly service = inject(OpportunitiesService);
  private readonly destroyRef = inject(DestroyRef);
  @Input() id = 'opportunity-category';
  @Input() label = 'Categoria';
  @Input() emptyLabel = 'Sem categoria';
  protected readonly categories = signal<readonly OpportunityCategoryDto[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.emptyLabel },
    ...this.categories().map((category) => ({ value: category.id, label: category.name })),
  ]);
  protected value = '';
  protected disabled = false;
  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  constructor() {
    this.service
      .categories(true)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((items) => this.categories.set(items));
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
  setDisabledState(disabled: boolean): void {
    this.disabled = disabled;
  }
  protected update(value: string): void {
    this.value = value;
    this.onChange(value);
  }
  protected blur(): void {
    this.onTouched();
  }
}
