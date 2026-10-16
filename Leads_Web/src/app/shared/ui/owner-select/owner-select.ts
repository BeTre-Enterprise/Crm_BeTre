import { Component, forwardRef, inject, Input, OnInit, signal, computed } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR, ReactiveFormsModule } from '@angular/forms';
import { take } from 'rxjs';

import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';
import type { SelectOption } from '../forms/select-option';
import { FormField } from '../forms/form-field/form-field';
import { Listbox } from '../forms/listbox/listbox';

@Component({
  selector: 'app-owner-select',
  imports: [FormField, Listbox, ReactiveFormsModule],
  templateUrl: './owner-select.html',
  styleUrl: './owner-select.scss',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => OwnerSelect),
      multi: true,
    },
  ],
})
export class OwnerSelect implements ControlValueAccessor, OnInit {
  private readonly users = inject(UsersLookupService);

  @Input() id = 'owner-select';
  @Input() label = 'Responsável';
  @Input() emptyLabel = 'Sem responsável';
  @Input() includeEmpty = true;
  @Input() hint = 'Selecione um usuário ativo.';

  protected readonly options = signal<readonly OwnerOption[]>([]);

  /**
   * O nome vira rotulo e o e-mail vira descricao, em vez de "Nome (email)" numa linha so:
   * o menu do DS tem duas linhas por opcao, e e o e-mail que desempata homonimo.
   */
  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => {
    const head: SelectOption[] = this.includeEmpty ? [{ value: '', label: this.emptyLabel }] : [];
    if (this.selectedValueMissing()) {
      head.push({ value: this.value, label: 'Responsável atual não encontrado na lista' });
    }
    return [
      ...head,
      ...this.options().map((owner) => {
        const suffix = owner.email ? ` (${owner.email})` : '';
        const name =
          suffix && owner.label.endsWith(suffix)
            ? owner.label.slice(0, -suffix.length)
            : owner.label;
        return {
          value: owner.id,
          label: name || owner.label,
          description: name ? owner.email || undefined : undefined,
        };
      }),
    ];
  });
  protected readonly loading = signal(true);
  protected value = '';
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.users
      .getOwnerOptions()
      .pipe(take(1))
      .subscribe((options) => {
        this.options.set(options);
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

  protected selectedValueMissing(): boolean {
    return !!this.value && !this.options().some((option) => option.id === this.value);
  }
}
