import { Component, computed, input } from '@angular/core';

import { FormControlBase } from '../form-control-base';
import { FormField } from '../form-field/form-field';
import { Listbox } from '../listbox/listbox';
import type { SelectOption } from '../select-option';

export type { SelectOption } from '../select-option';

/**
 * Seleção de valor único.
 *
 * Compõe `Listbox` em vez de um `<select>` nativo: a lista aberta do nativo é desenhada pelo
 * sistema operacional e não aceita os tokens do CRM. O contrato do campo — rótulo, dica,
 * erro, obrigatório e `ControlValueAccessor` — continua aqui; o teclado e o menu ficam no
 * primitive de apresentação.
 *
 * `preserveUnknownValue` cobre um caso real do CRM: um registro pode apontar para uma
 * opção que foi inativada depois (um responsável desligado, uma categoria arquivada).
 * Sem isso, abrir o formulário zeraria silenciosamente o campo ao salvar.
 */
@Component({
  selector: 'app-select-field',
  imports: [FormField, Listbox],
  templateUrl: './select-field.html',
})
export class SelectField extends FormControlBase<string> {
  readonly options = input.required<readonly SelectOption[]>();
  readonly emptyLabel = input<string | null>('Selecione');
  readonly preserveUnknownValue = input(true);
  readonly unknownValueLabel = input('Valor atual não está mais disponível');

  /**
   * O que o menu mostra: a opção vazia quando ela existe, o valor órfão quando ele existe,
   * e o vocabulário informado.
   *
   * A opção vazia continua **escolhível**, e não um mero placeholder: em barra de filtro ela
   * é "Todos", uma resposta legítima. Como placeholder, filtrar seria um caminho sem volta.
   */
  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => {
    const empty = this.emptyLabel();
    const head: SelectOption[] = empty ? [{ value: '', label: empty }] : [];
    if (this.hasUnknownValue)
      head.push({ value: this.value() ?? '', label: this.unknownValueLabel() });
    return [...head, ...this.options()];
  });

  protected get hasUnknownValue(): boolean {
    const current = this.value();
    if (!this.preserveUnknownValue() || !current) return false;
    return !this.options().some((option) => option.value === current);
  }

  /** Mesma associação que o campo nativo publicava: erro tem precedência sobre a dica. */
  protected get describedBy(): string | null {
    if (this.errorMessage) return `${this.controlId()}-error`;
    return this.hint() ? `${this.controlId()}-hint` : null;
  }
}
