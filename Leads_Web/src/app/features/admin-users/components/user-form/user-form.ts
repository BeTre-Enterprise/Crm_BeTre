import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import type { AuthRole } from '@core/auth/auth.models';

import { roleLabel, USER_ROLES, type UserDto } from '../../models/admin-users.models';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';

export interface UserFormPayload {
  name: string;
  email: string;
  roles: readonly AuthRole[];
}

@Component({
  selector: 'app-user-form',
  imports: [FormErrorSummary, InlineMessage, ReactiveFormsModule, TextField],
  templateUrl: './user-form.html',
  styleUrl: './user-form.scss',
})
export class UserForm implements OnChanges {
  @Input() user: UserDto | null = null;
  @Input() saving = false;
  @Input() apiErrors: readonly string[] = [];
  @Input() createMode = false;

  @Output() readonly submitted = new EventEmitter<UserFormPayload>();
  @Output() readonly cancelled = new EventEmitter<void>();

  protected readonly availableRoles = USER_ROLES;
  protected readonly roleLabel = roleLabel;
  protected submitAttempted = false;

  protected readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(120)],
    }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(254)],
    }),
    confirmEmail: new FormControl('', { nonNullable: true }),
    Admin: new FormControl(false, { nonNullable: true }),
    GestorComercial: new FormControl(false, { nonNullable: true }),
    Comercial: new FormControl(false, { nonNullable: true }),
    Leitura: new FormControl(false, { nonNullable: true }),
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['createMode']) {
      // No convite, o e-mail é o único caminho até a conta: um erro de digitação manda o
      // link para outra pessoa, ou para lugar nenhum, e o convidado nunca entra. Por isso
      // a conferência só existe na criação.
      this.form.controls.confirmEmail.setValidators(
        this.createMode ? [Validators.required, Validators.email] : [],
      );
      this.form.controls.confirmEmail.updateValueAndValidity();
    }

    if (changes['user'] && this.user) {
      const roles = new Set(this.user.roles);
      this.form.patchValue({
        name: this.user.name ?? '',
        email: this.user.email ?? '',
        confirmEmail: this.user.email ?? '',
        Admin: roles.has('Admin'),
        GestorComercial: roles.has('GestorComercial'),
        Comercial: roles.has('Comercial'),
        Leitura: roles.has('Leitura'),
      });
    }
  }

  protected submit(): void {
    this.submitAttempted = true;

    if (
      this.form.invalid ||
      !this.selectedRoles().length ||
      (this.createMode && !this.emailsMatch())
    ) {
      this.form.markAllAsTouched();
      this.focusFirstInvalidControl();
      return;
    }

    const raw = this.form.getRawValue();
    this.submitted.emit({
      name: raw.name.trim(),
      email: raw.email.trim().toLowerCase(),
      roles: this.selectedRoles(),
    });
  }

  protected selectedRoles(): readonly AuthRole[] {
    const raw = this.form.getRawValue();
    return this.availableRoles.filter((role) => raw[role]);
  }

  /**
   * A conferência de e-mail é a única validação que um campo não descobre sozinho: ela
   * depende do outro campo. O resto das mensagens vem dos validadores, pelo próprio
   * `TextField`.
   */
  protected confirmEmailMismatch(): boolean {
    const control = this.form.controls.confirmEmail;
    if (!control.touched && !control.dirty) return false;

    return !this.emailsMatch();
  }

  protected emailsMatch(): boolean {
    return (
      this.form.controls.email.value.trim().toLowerCase() ===
      this.form.controls.confirmEmail.value.trim().toLowerCase()
    );
  }

  protected validationSummary(): readonly string[] {
    if (!this.submitAttempted) return [];

    const errors: string[] = [];
    if (this.form.controls.name.invalid) errors.push('Informe o nome do usuário.');
    if (this.form.controls.email.invalid) errors.push('Informe um e-mail válido.');
    if (this.createMode && !this.emailsMatch()) errors.push('Os e-mails precisam ser iguais.');
    if (!this.selectedRoles().length) errors.push('Selecione pelo menos um papel.');
    return errors;
  }

  private focusFirstInvalidControl(): void {
    queueMicrotask(() => {
      document.querySelector<HTMLElement>('.user-form input.ng-invalid')?.focus();
    });
  }
}
