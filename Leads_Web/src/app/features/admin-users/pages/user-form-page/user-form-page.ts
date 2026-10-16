import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, of } from 'rxjs';

import { ToastService } from '@core/services/toast.service';
import { normalizeApiError } from '@core/errors/api-error-normalizer';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';

import { UserForm, type UserFormPayload } from '../../components/user-form/user-form';
import type { UserDto } from '../../models/admin-users.models';
import { AdminUsersService } from '../../services/admin-users.service';

@Component({
  selector: 'app-user-form-page',
  imports: [ConfirmDialog, ErrorState, LoadingState, PageHeader, UserForm],
  templateUrl: './user-form-page.html',
})
export class UserFormPage {
  private readonly users = inject(AdminUsersService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);

  protected readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly isEdit = this.id !== null;
  protected readonly loading = signal(this.isEdit);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly formErrors = signal<readonly string[]>([]);
  protected readonly user = signal<UserDto | null>(null);
  protected readonly pendingCriticalChange = signal<UserFormPayload | null>(null);

  constructor() {
    if (!this.isEdit) return;

    this.users
      .getById(this.id ?? '')
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o usuário.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((user) => this.user.set(user));
  }

  protected save(payload: UserFormPayload): void {
    const critical = this.criticalRoleChange(payload);

    if (critical) {
      // Conceder ou tirar Admin muda o que a pessoa pode fazer no CRM inteiro, e o formulário
      // não distingue isso de corrigir um nome: um clique em "Salvar" faria as duas coisas
      // com o mesmo peso. A confirmação existe para separar as duas.
      this.pendingCriticalChange.set(payload);
      return;
    }

    this.persist(payload);
  }

  protected confirmCriticalChange(): void {
    const payload = this.pendingCriticalChange();
    this.pendingCriticalChange.set(null);
    if (payload) this.persist(payload);
  }

  /**
   * A mudança que vale confirmar é ganhar ou perder Admin. Trocar Comercial por Leitura
   * também muda acesso, mas dentro da operação comercial — confirmar tudo treina o
   * administrador a clicar em "Confirmar" sem ler.
   */
  protected criticalRoleChange(payload: UserFormPayload): 'granted' | 'revoked' | null {
    const current = this.user();
    if (!this.isEdit || !current) return null;

    const had = current.roles.includes('Admin');
    const will = payload.roles.includes('Admin');

    if (!had && will) return 'granted';
    if (had && !will) return 'revoked';
    return null;
  }

  protected criticalChangeMessage(): string {
    const payload = this.pendingCriticalChange();
    if (!payload) return '';

    return this.criticalRoleChange(payload) === 'granted'
      ? `${payload.name} passa a administrar o CRM: gestão de usuários, configuração do funil, auditoria e LGPD.`
      : `${payload.name} deixa de administrar o CRM e perde acesso a usuários, configuração do funil, auditoria e LGPD. O último admin ativo não pode perder o papel.`;
  }

  private persist(payload: UserFormPayload): void {
    this.saving.set(true);
    this.formErrors.set([]);

    const request$ = this.isEdit
      ? this.users.update(this.id ?? '', {
          name: payload.name,
          email: payload.email,
          roles: payload.roles,
        })
      : this.users.create({
          name: payload.name,
          email: payload.email,
          roles: payload.roles,
        });

    request$
      .pipe(
        catchError((error: unknown) => {
          this.formErrors.set(
            toAdminErrors(error, [
              'Não foi possível salvar o usuário. Revise os campos, papéis e e-mail informado.',
            ]),
          );
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((user) => {
        if (!user?.id) return;

        if (this.isEdit) {
          this.toasts.success('Acesso atualizado', 'Papéis e identidade foram salvos.');
        } else {
          this.toasts.success(
            'Convite enviado',
            `${user.email} recebeu um link de uso único para definir a própria senha.`,
          );
        }

        void this.router.navigate(['/app/users', user.id]);
      });
  }

  protected cancel(): void {
    void this.router.navigate(this.isEdit ? ['/app/users', this.id] : ['/app/users']);
  }
}

function toAdminErrors(error: unknown, fallback: readonly string[]): readonly string[] {
  const normalized = normalizeApiError(error);
  const fieldErrors = normalized.fieldErrors.map((item) => item.message).filter(Boolean);

  if (fieldErrors.length) return fieldErrors;
  if (normalized.message && normalized.message !== 'Validation failed') return [normalized.message];
  return fallback;
}
