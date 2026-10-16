import { Component, Input, OnChanges, SimpleChanges, forwardRef } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

import {
  currencyOption,
  currencySymbol,
  formatCurrencyInput,
  parseCurrencyInput,
} from '@shared/utils/currency';

@Component({
  selector: 'app-money-input',
  templateUrl: './money-input.html',
  styleUrl: './money-input.scss',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => MoneyInput),
      multi: true,
    },
  ],
})
export class MoneyInput implements ControlValueAccessor, OnChanges {
  @Input() currency = 'BRL';
  @Input() sign: '' | '+' | '-' = '';
  @Input() minimum = 0;
  @Input() ariaLabel = 'Valor';

  protected value: number | null = null;
  protected displayValue = '';
  protected disabled = false;
  protected readonly inputMode = 'decimal' as const;

  private onChange: (value: number | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  protected get prefix(): string {
    return `${this.sign ? `${this.sign} ` : ''}${currencySymbol(this.currency)}`;
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['currency']) this.syncDisplay();
  }

  writeValue(value: number | null): void {
    this.value = value === null || value === undefined ? null : Number(value);
    this.syncDisplay();
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled = disabled;
  }

  protected focus(): void {
    const option = currencyOption(this.currency);
    const decimal = new Intl.NumberFormat(option.locale)
      .formatToParts(1.1)
      .find((part) => part.type === 'decimal')?.value;
    this.displayValue =
      this.value === null ? '' : String(this.value).replace('.', decimal ?? '.');
  }

  protected input(event: Event): void {
    this.displayValue = (event.target as HTMLInputElement).value;
    const parsed = parseCurrencyInput(this.displayValue, this.currency);
    this.value = parsed;
    this.onChange(parsed);
  }

  protected blur(): void {
    if (this.value !== null && this.value < this.minimum) {
      this.value = this.minimum;
      this.onChange(this.value);
    }
    this.syncDisplay();
    this.onTouched();
  }

  private syncDisplay(): void {
    this.displayValue =
      this.value === null ? '' : formatCurrencyInput(this.value, this.currency);
  }
}
