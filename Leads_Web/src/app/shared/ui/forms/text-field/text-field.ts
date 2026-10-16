import { Component, input } from '@angular/core';

import { FormControlBase } from '../form-control-base';
import { FormField } from '../form-field/form-field';

export type TextFieldType =
  | 'text'
  | 'email'
  | 'url'
  | 'tel'
  | 'search'
  | 'password'
  | 'number'
  | 'date'
  | 'datetime-local';

/** Entrada de texto de uma linha, com rótulo, dica e erro já ligados. */
@Component({
  selector: 'app-text-field',
  imports: [FormField],
  templateUrl: './text-field.html',
})
export class TextField extends FormControlBase<string> {
  readonly type = input<TextFieldType>('text');
  readonly inputMode = input<string | null>(null);
  readonly maxLength = input<number | null>(null);
  readonly step = input<string | null>(null);
  /**
   * Limites do controle numerico/data. Vinham faltando ao lado de `step`: sem eles a tela
   * escrevia o input a mao so para conseguir dizer `min="0"`, e perdia junto o rotulo, o
   * erro e o ARIA do primitive.
   */
  readonly min = input<string | number | null>(null);
  readonly max = input<string | number | null>(null);
}
