import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import { CheckboxField } from '@shared/ui/forms/checkbox-field/checkbox-field';
import { SelectField } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';

@Component({
  imports: [CheckboxField, ReactiveFormsModule, SelectField, TextField, TextareaField],
  template: `
    <form [formGroup]="form">
      <app-text-field
        controlId="host-name"
        label="Nome"
        formControlName="name"
        hint="Nome completo."
      />
      <app-textarea-field controlId="host-notes" label="Notas" formControlName="notes" />
      <app-select-field
        controlId="host-stage"
        label="Etapa"
        formControlName="stage"
        [options]="options"
      />
      <app-checkbox-field
        controlId="host-primary"
        label="Contato principal"
        formControlName="isPrimary"
      />
    </form>
  `,
})
class HostComponent {
  readonly options = [
    { value: 'discovery', label: 'Descoberta' },
    { value: 'proposal', label: 'Proposta' },
  ];

  readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    notes: new FormControl('', { nonNullable: true }),
    stage: new FormControl('', { nonNullable: true }),
    isPrimary: new FormControl(false, { nonNullable: true }),
  });
}

function setup() {
  const fixture = TestBed.configureTestingModule({ imports: [HostComponent] }).createComponent(
    HostComponent,
  );
  fixture.detectChanges();

  const element = fixture.nativeElement as HTMLElement;
  return { fixture, element, host: fixture.componentInstance };
}

describe('form primitives', () => {
  it('should associate every label with its control', () => {
    const { element } = setup();

    for (const id of ['host-name', 'host-notes', 'host-stage', 'host-primary']) {
      const control = element.querySelector(`#${id}`);
      const label = element.querySelector<HTMLLabelElement>(`label[for="${id}"]`);

      expect(control, `controle ${id}`).toBeTruthy();
      expect(label, `rótulo de ${id}`).toBeTruthy();
    }
  });

  it('should describe the control by its hint while there is no error', () => {
    const { element } = setup();
    const input = element.querySelector<HTMLInputElement>('#host-name');

    expect(input?.getAttribute('aria-describedby')).toBe('host-name-hint');
    expect(element.querySelector('#host-name-hint')?.textContent?.trim()).toBe('Nome completo.');
  });

  it('should stay quiet until the user interacts', () => {
    const { fixture, element, host } = setup();


    expect(element.querySelector('[role="alert"]')).toBeNull();

    host.form.controls.name.markAsTouched();
    fixture.detectChanges();

    expect(element.querySelector('#host-name-error')?.textContent?.trim()).toBe('Informe nome.');
  });

  it('should mark the control as invalid and describe it by the error', () => {
    const { fixture, element, host } = setup();

    host.form.controls.name.markAsTouched();
    fixture.detectChanges();

    const input = element.querySelector<HTMLInputElement>('#host-name');
    expect(input?.getAttribute('aria-invalid')).toBe('true');
    expect(input?.getAttribute('aria-describedby')).toBe('host-name-error');
    expect(element.querySelector('#host-name-error')?.getAttribute('role')).toBe('alert');
  });

  it('should derive the required marker from the validator', () => {
    const { element } = setup();

    const nameLabel = element.querySelector('label[for="host-name"]');
    const notesLabel = element.querySelector('label[for="host-notes"]');

    expect(nameLabel?.textContent).toContain('obrigatório');
    expect(nameLabel?.getAttribute('aria-required')).toBeNull();
    expect(element.querySelector('#host-name')?.getAttribute('aria-required')).toBe('true');
    expect(notesLabel?.textContent).not.toContain('obrigatório');
  });

  it('should let the API error win over the local validator', () => {
    const { fixture, element, host } = setup();

    host.form.controls.name.setValue('Cliente Alfa');
    host.form.controls.name.setErrors({
      required: true,
      api: 'Já existe um contato com esse nome.',
    });
    host.form.controls.name.markAsTouched();
    fixture.detectChanges();

    expect(element.querySelector('#host-name-error')?.textContent?.trim()).toBe(
      'Já existe um contato com esse nome.',
    );
  });

  it('should write the typed value back into the form control', () => {
    const { fixture, element, host } = setup();

    const input = element.querySelector<HTMLInputElement>('#host-name')!;
    input.value = 'Cliente Beta';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(host.form.controls.name.value).toBe('Cliente Beta');
  });

  it('should keep a stored value that is no longer an option', () => {
    const { fixture, element, host } = setup();



    host.form.controls.stage.setValue('legacy-stage');
    fixture.detectChanges();


    const trigger = element.querySelector<HTMLButtonElement>('#host-stage')!;
    expect(trigger.textContent).toContain('Valor atual não está mais disponível');

    trigger.click();
    fixture.detectChanges();

    const selected = document.querySelector('#host-stage-listbox [aria-selected="true"]');
    expect(selected?.textContent).toContain('Valor atual não está mais disponível');
  });

  it('should toggle the checkbox and expose a clickable label', () => {
    const { fixture, element, host } = setup();

    const checkbox = element.querySelector<HTMLInputElement>('#host-primary')!;
    expect(checkbox.type).toBe('checkbox');


    element.querySelector<HTMLLabelElement>('label[for="host-primary"]')!.click();
    fixture.detectChanges();

    expect(host.form.controls.isPrimary.value).toBe(true);
  });

  it('should reflect the disabled state coming from the form', () => {
    const { fixture, element, host } = setup();

    host.form.controls.name.disable();
    fixture.detectChanges();

    expect(element.querySelector<HTMLInputElement>('#host-name')?.disabled).toBe(true);
  });

  it('should keep every control reachable by keyboard', () => {
    const { element } = setup();


    for (const id of ['host-name', 'host-notes', 'host-stage', 'host-primary']) {
      const control = element.querySelector<HTMLElement>(`#${id}`)!;
      expect(control.getAttribute('tabindex'), `tabindex de ${id}`).toBeNull();

      control.focus();
      expect(document.activeElement, `foco em ${id}`).toBe(control);
    }
  });
});

describe('FormControlBase explicit error', () => {
  @Component({
    imports: [ReactiveFormsModule, TextField],
    template: `
      <form [formGroup]="form">
        <app-text-field label="Confirmar e-mail" formControlName="confirmEmail" [error]="error()" />
      </form>
    `,
  })
  class CrossFieldHost {
    readonly form = new FormGroup({ confirmEmail: new FormControl('') });
    readonly error = signal<string | null>(null);
  }

  it('should show an error the control cannot derive on its own', async () => {
    await TestBed.configureTestingModule({ imports: [CrossFieldHost] }).compileComponents();
    const fixture = TestBed.createComponent(CrossFieldHost);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.ui-field-error')).toBeNull();


    fixture.componentInstance.error.set('Os e-mails precisam ser iguais.');
    fixture.detectChanges();

    const error = compiled.querySelector('.ui-field-error');
    expect(error?.textContent?.trim()).toBe('Os e-mails precisam ser iguais.');
    expect(compiled.querySelector('input')?.getAttribute('aria-invalid')).toBe('true');
    expect(compiled.querySelector('input')?.getAttribute('aria-describedby')).toContain('-error');
  });
});
