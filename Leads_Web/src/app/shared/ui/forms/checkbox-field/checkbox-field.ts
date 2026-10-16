import { Component } from '@angular/core';

import { FormControlBase } from '../form-control-base';

/**
 * Caixa de seleção com rótulo clicável.
 *
 * Não usa `FormField` porque a estrutura é outra: aqui o rótulo fica **ao lado** do
 * controle e o próprio rótulo é a área de clique, o que também resolve o alvo de toque.
 */
@Component({
  selector: 'app-checkbox-field',
  templateUrl: './checkbox-field.html',
  styleUrl: './checkbox-field.scss',
})
export class CheckboxField extends FormControlBase<boolean> {}
