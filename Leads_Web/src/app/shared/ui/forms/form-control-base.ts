import { Directive, inject, input, Injector, signal, type OnInit } from '@angular/core';
import { NgControl, Validators, type ControlValueAccessor } from '@angular/forms';

import { resolveFieldError } from './field-errors';

let nextControlId = 0;

/**
 * Base dos controles de formulário do Design System.
 *
 * Cada controle é um `ControlValueAccessor` que também **lê** o próprio `NgControl`, e
 * é por isso que a mensagem de erro aparece sozinha: o formulário não precisa mais
 * carregar um `fieldError('nome')` para cada campo, padrão que se repetia em todas as
 * telas e divergia entre elas.
 *
 * O `NgControl` é obtido do injector em `ngOnInit`, e não injetado no construtor:
 * registrar `NG_VALUE_ACCESSOR` e pedir `NgControl` ao mesmo tempo cria dependência
 * circular. Aqui o próprio controle se registra como accessor.
 */
@Directive()
export abstract class FormControlBase<T> implements ControlValueAccessor, OnInit {
  private readonly injector = inject(Injector);

  readonly label = input.required<string>();
  readonly controlId = input<string>(`control-${nextControlId++}`);
  readonly hint = input<string | null>(null);
  readonly placeholder = input<string>('');
  readonly required = input(false);
  readonly readOnly = input(false);
  readonly autocomplete = input<string | null>(null);

  /**
   * Erro que o controle não tem como descobrir sozinho: validação cruzada entre campos e
   * erro de campo devolvido pela API. Tem precedência sobre a mensagem derivada dos
   * validadores e aparece assim que é informado — quem informa já sabe que houve erro.
   */
  readonly error = input<string | null>(null);

  protected ngControl: NgControl | null = null;

  /**
   * Valor e estado de desabilitado como signals: `writeValue` e `setDisabledState` são
   * chamados pelo Angular Forms fora do ciclo de detecção do componente, e um campo
   * simples deixaria o template dessincronizado — em modo de desenvolvimento isso
   * aparece como `ExpressionChangedAfterItHasBeenCheckedError`.
   */
  protected readonly value = signal<T | null>(null);
  protected readonly disabled = signal(false);

  private onChange: (value: T | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.ngControl = this.injector.get(NgControl, null, { optional: true, self: true });
    if (this.ngControl) this.ngControl.valueAccessor = this;
  }

  writeValue(value: T | null): void {
    this.value.set(value);
  }

  registerOnChange(fn: (value: T | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
  }

  /** Mensagem exibida apenas depois que o usuário interagiu ou tentou enviar. */
  protected get errorMessage(): string | null {
    const explicit = this.error();
    if (explicit) return explicit;

    const control = this.ngControl?.control;
    if (!control || (!control.touched && !control.dirty)) return null;

    return resolveFieldError(control.errors, this.label());
  }

  /**
   * `hasValidator` compara por referência, e `Validators.required` é a mesma referência
   * em toda a aplicação — então o controle detecta a obrigatoriedade sozinho, sem que o
   * formulário precise repetir `[required]` no template.
   */
  protected get isRequired(): boolean {
    return this.required() || this.ngControl?.control?.hasValidator(Validators.required) === true;
  }

  protected emit(value: T | null): void {
    this.value.set(value);
    this.onChange(value);
  }

  protected touch(): void {
    this.onTouched();
  }
}
