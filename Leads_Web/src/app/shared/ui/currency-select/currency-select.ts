import { Component, forwardRef } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

import { CURRENCY_OPTIONS } from '@shared/utils/currency';
import type { SelectOption } from '../forms/select-option';
import { Listbox } from '../forms/listbox/listbox';

@Component({
  selector: 'app-currency-select',
  imports: [Listbox],
  templateUrl: './currency-select.html',
  styleUrl: './currency-select.scss',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CurrencySelect),
      multi: true,
    },
  ],
})
export class CurrencySelect implements ControlValueAccessor {
  protected readonly options = CURRENCY_OPTIONS;

  protected readonly listboxOptions: readonly SelectOption[] = CURRENCY_OPTIONS.map((option) => ({
    value: option.code,
    label: `${option.flag} ${option.code}`,
    description: option.label,
  }));
  protected value = 'BRL';
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: string | null): void {
    this.value = value?.trim().toUpperCase() || 'BRL';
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

  protected update(next: string): void {
    this.value = next;
    this.onChange(this.value);
    this.onTouched();
  }

  protected touch(): void {
    this.onTouched();
  }
}
