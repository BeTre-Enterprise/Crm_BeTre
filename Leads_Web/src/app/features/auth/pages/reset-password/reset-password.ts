import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { APP_BRANDING } from '@shared/branding/app-branding';
import { BRAND_ASSETS } from '@shared/branding/brand-assets';

@Component({
  selector: 'app-reset-password',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './reset-password.html',
  styleUrl: '../login/login.scss',
})
export class ResetPassword {
  protected readonly brandAssets = BRAND_ASSETS;
  protected readonly branding = APP_BRANDING;
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);

  protected readonly submitting = signal(false);
  protected readonly completed = signal(false);
  protected readonly error = signal('');
  protected readonly form = new FormGroup({
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(10)],
    }),
    confirmPassword: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });

  protected submit(): void {
    if (
      this.form.invalid ||
      this.form.controls.password.value !== this.form.controls.confirmPassword.value
    ) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.auth
      .resetPassword(
        this.route.snapshot.queryParamMap.get('token') ?? '',
        this.form.controls.password.value,
      )
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.completed.set(true);
        },
        error: () => {
          this.submitting.set(false);
          this.error.set('O link é inválido ou expirou. Solicite uma nova redefinição.');
        },
      });
  }
}
