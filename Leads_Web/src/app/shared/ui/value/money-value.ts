import { Component, Input } from '@angular/core';

import { MoneyPipe } from '@shared/pipes/money.pipe';

@Component({
  selector: 'app-money-value',
  imports: [MoneyPipe],
  templateUrl: './money-value.html',
  styleUrl: './value.scss',
})
export class MoneyValue {
  @Input() value: number | null | undefined = null;
  @Input() currency = 'BRL';
  @Input() sign: 'negative' | 'positive' | 'none' = 'none';
}
