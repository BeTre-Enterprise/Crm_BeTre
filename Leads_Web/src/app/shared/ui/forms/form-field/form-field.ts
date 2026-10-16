import { Component, computed, input } from '@angular/core';

let nextId = 0;

/**
 * Estrutura de um campo de formulário: rótulo associado, conteúdo, dica e erro.
 *
 * Existe para que a associação `label`/`for`, o `aria-describedby` e a região de erro
 * sejam feitos uma vez, e não reescritos a cada formulário — que é como o `id` acaba
 * divergindo do `for` e o leitor de tela deixa de anunciar o rótulo.
 *
 * O espaço da linha de feedback é reservado (`--field-feedback-min-height`), então o
 * formulário não salta quando um erro aparece.
 */
@Component({
  selector: 'app-form-field',
  templateUrl: './form-field.html',
  styleUrl: './form-field.scss',
})
export class FormField {
  readonly label = input.required<string>();
  readonly controlId = input<string>(`field-${nextId++}`);
  readonly hint = input<string | null>(null);
  readonly error = input<string | null>(null);
  readonly required = input(false);
  /** Deixa o rótulo acessível apenas a leitores de tela, quando o contexto já o diz. */
  readonly hideLabel = input(false);

  protected readonly hintId = computed(() => `${this.controlId()}-hint`);
  protected readonly errorId = computed(() => `${this.controlId()}-error`);
}
