import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

// A chamada vem direto do serviço gerado, e não do `AuthService`: pedir troca de e-mail é
// uma ação de perfil, não um assunto de sessão. Enquanto morava lá, o `AuthService` — que é
// carregado no arranque, pelas guardas e pelo interceptor — arrastava a classe gerada
// `ApiApiService` inteira, 192 kB com 235 métodos, para o bundle inicial por causa de um
// único método. Classe não se poda por método.
import { ApiApiService } from '@core/api/generated/services/api-api.service';
import { AuthService } from '@core/auth/auth.service';
import {
  DEFAULT_TIME_ZONE,
  UserPreferencesService,
} from '@core/preferences/user-preferences.service';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ToastService } from '@core/services/toast.service';
import { ThemeService } from '@core/theme/theme.service';
import type { ThemePreference } from '@core/theme/theme.models';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { Listbox } from '@shared/ui/forms/listbox/listbox';

@Component({
  selector: 'app-settings-page',
  imports: [FormField, FormsModule, Listbox, PageHeader, TextField, TextareaField],
  templateUrl: './settings.html',
  styleUrl: './settings.scss',
})
export class SettingsPage {
  private readonly preferencesService = inject(UserPreferencesService);
  private readonly themeService = inject(ThemeService);
  private readonly toasts = inject(ToastService);
  private readonly api = inject(ApiApiService);
  protected readonly auth = inject(AuthService);
  protected readonly preferences = this.preferencesService.preferences;
  protected readonly timeZones = [
    { value: DEFAULT_TIME_ZONE, label: 'Brasil - Brasília (UTC-03)' },
    { value: 'America/Manaus', label: 'Brasil - Manaus (UTC-04)' },
    { value: 'America/Rio_Branco', label: 'Brasil - Rio Branco (UTC-05)' },
    { value: 'UTC', label: 'UTC' },
    { value: 'Europe/London', label: 'Londres (UTC/GMT)' },
  ] as const;
  protected readonly themePreference = this.themeService.preference;
  protected readonly resolvedTheme = this.themeService.resolved;
  protected readonly themeOptions: readonly {
    value: ThemePreference;
    label: string;
    description: string;
  }[] = [
    {
      value: 'system',
      label: 'Seguir o sistema',
      description: 'Acompanha a aparência do seu computador e muda junto com ela.',
    },
    {
      value: 'light',
      label: 'Claro',
      description: 'Fundo em papel, para ambientes bem iluminados.',
    },
    { value: 'dark', label: 'Escuro', description: 'Fundo profundo, padrão do Crm_BeTre.' },
  ];

  protected requestedEmail = '';
  protected emailChangeReason = '';
  protected readonly requestingEmailChange = signal(false);

  protected updateTimeZone(timeZone: string): void {
    this.preferencesService.update({ timeZone });
  }

  protected selectTheme(theme: ThemePreference): void {
    this.themeService.set(theme);
  }

  protected requestEmailChange(): void {
    const email = this.requestedEmail.trim();
    if (!email || !email.includes('@')) {
      this.toasts.warning('Revise o e-mail', 'Informe o novo endereço desejado.');
      return;
    }
    this.requestingEmailChange.set(true);
    this.api
      .requestEmailChange({
        body: { requestedEmail: email, reason: this.emailChangeReason.trim() || undefined },
      })
      .pipe(finalize(() => this.requestingEmailChange.set(false)))
      .subscribe({
        next: () => {
          this.requestedEmail = '';
          this.emailChangeReason = '';
          this.toasts.success(
            'Solicitação enviada',
            'A equipe BeTre recebeu o pedido e entrará em contato para validar a alteração.',
          );
        },
        error: () =>
          this.toasts.error('Não foi possível enviar', 'Tente novamente em alguns instantes.'),
      });
  }
}
