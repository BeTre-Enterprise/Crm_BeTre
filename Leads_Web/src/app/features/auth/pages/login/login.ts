import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { FormErrorMapper } from '@core/errors/form-error-mapper';
import { internalReturnUrl } from '@core/navigation/list-url-state';
import { BRAND_ASSETS } from '@shared/branding/brand-assets';
import { APP_BRANDING } from '@shared/branding/app-branding';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  // O convite comercial da tela de entrada monta endereço e assunto a partir da marca, em vez
  // de repetir o e-mail e o nome do produto dentro de um `mailto:` escapado à mão.
  protected readonly salesMailto = `mailto:${APP_BRANDING.commercialEmail}?subject=${encodeURIComponent(
    `Contato comercial - ${APP_BRANDING.productName}`,
  )}`;

  protected readonly brandAssets = BRAND_ASSETS;
  protected readonly branding = APP_BRANDING;
  private readonly auth = inject(AuthService);
  private readonly formErrors = inject(FormErrorMapper);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly isSubmitting = signal(false);
  protected readonly auxiliarySubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly panel = signal<'login' | 'forgot' | 'access'>('login');
  protected readonly showPassword = signal(false);
  protected readonly sessionMessage = computed(() =>
    this.route.snapshot.queryParamMap.get('reason') === 'expired'
      ? 'Sua sessão expirou. Entre novamente para continuar.'
      : null,
  );

  protected readonly form = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });

  protected readonly forgotForm = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
  });

  protected readonly accessForm = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    company: new FormControl('', { nonNullable: true }),
    message: new FormControl('', { nonNullable: true }),
  });

  protected submit(): void {
    this.errorMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        void this.router.navigateByUrl(
          internalReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')),
        );
      },
      error: (error: unknown) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(this.toLoginErrorMessage(error));
      },
    });
  }

  protected openPanel(panel: 'login' | 'forgot' | 'access'): void {
    this.panel.set(panel);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    if (panel === 'forgot' && this.form.controls.email.value) {
      this.forgotForm.controls.email.setValue(this.form.controls.email.value);
    }
  }

  protected submitForgotPassword(): void {
    if (this.forgotForm.invalid) {
      this.forgotForm.markAllAsTouched();
      return;
    }

    this.auxiliarySubmitting.set(true);
    this.auth.requestPasswordReset(this.forgotForm.controls.email.value).subscribe({
      next: () => {
        this.auxiliarySubmitting.set(false);
        this.successMessage.set(
          'Se o e-mail estiver cadastrado, você receberá um link de redefinição em instantes.',
        );
      },
      error: () => {
        this.auxiliarySubmitting.set(false);
        this.errorMessage.set('Não foi possível solicitar a redefinição agora.');
      },
    });
  }

  protected submitAccessRequest(): void {
    if (this.accessForm.invalid) {
      this.accessForm.markAllAsTouched();
      return;
    }

    this.auxiliarySubmitting.set(true);
    this.auth.requestAccess(this.accessForm.getRawValue()).subscribe({
      next: () => {
        this.auxiliarySubmitting.set(false);
        this.successMessage.set('Solicitação enviada. O time BeTre entrará em contato.');
        this.accessForm.reset();
      },
      error: () => {
        this.auxiliarySubmitting.set(false);
        this.errorMessage.set('Não foi possível enviar a solicitação agora.');
      },
    });
  }

  protected apiError(controlName: 'email' | 'password'): string | null {
    return this.formErrors.getApiError(this.form.controls[controlName]);
  }

  private toLoginErrorMessage(error: unknown): string {
    const mappedMessage = this.formErrors.applyApiError(this.form, error);

    if (mappedMessage === null) {
      return 'Revise os campos destacados.';
    }

    if (error instanceof HttpErrorResponse && (error.status === 400 || error.status === 401)) {
      return 'E-mail ou senha inválidos.';
    }

    if (error instanceof HttpErrorResponse && error.status === 0) {
      return 'Não foi possível conectar à API. Verifique se o backend está rodando e liberado para o frontend.';
    }

    return mappedMessage || 'Não foi possível entrar agora. Tente novamente em instantes.';
  }
}
