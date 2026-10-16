import { Component, input } from '@angular/core';

import { FormControlBase } from '../form-control-base';
import { FormField } from '../form-field/form-field';

/** Entrada de texto longo. Mesma semântica de rótulo, dica e erro do `TextField`. */
@Component({
  selector: 'app-textarea-field',
  imports: [FormField],
  templateUrl: './textarea-field.html',
})
export class TextareaField extends FormControlBase<string> {
  readonly rows = input(4);
  readonly maxLength = input<number | null>(null);
}
