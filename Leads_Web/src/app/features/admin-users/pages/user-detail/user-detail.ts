import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, map, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { normalizeApiError } from '@core/errors/api-error-normalizer';
import { ToastService } from '@core/services/toast.service';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { PageHeader } from '@shared/ui/page-header/page-header';

import { UserAccessHistory } from '../../components/user-access-history/user-access-history';
import { UserAccessPanel } from '../../components/user-access-panel/user-access-panel';
import { UserRolesDisplay } from '../../components/user-roles-display/user-roles-display';
import { UserStatusBadge } from '../../components/user-status-badge/user-status-badge';
import type { UserAccess, UserAccessEvent, UserDto } from '../../models/admin-users.models';
import { AdminUsersService } from '../../services/admin-users.service';
import { DescriptionList } from '@shared/ui/description-list/description-list';
import { DescriptionItem } from '@shared/ui/description-list/description-item';

@Component({
  selector: 'app-user-detail-page',
  imports: [ConfirmDialog, DateTimePipe, DescriptionItem, DescriptionList, ErrorState, LoadingState, PageHeader, RouterLink, UserAccessHistory, UserAccessPanel, UserRolesDisplay, UserStatusBadge],
  templateUrl: './user-detail.html',
  styleUrl: './user-detail.scss',
})
export class UserDetailPage {
  private readonly users = inject(AdminUsersService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);

  protected readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly loading = signal(true);
  protected readonly actionLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly actionError = signal('');
  protected readonly resetErrors = signal<readonly string[]>([]);
  protected readonly user = signal<UserDto | null>(null);
  protected readonly activateOpen = signal(false);
  protected readonly deactivateOpen = signal(false);
  protected readonly deleteOpen = signal(false);
  protected readonly resetOpen = signal(false);
  protected readonly access = signal<UserAccess | null>(null);
  protected readonly historyEvents = signal<readonly UserAccessEvent[]>([]);
  protected readonly historyLoading = signal(false);

  /** O histórico sai da auditoria, e ler auditoria é permissão própria. */
  protected readonly canReadHistory = computed(() => this.auth.can('audit.read'));
  protected readonly canManage = computed(() => this.auth.can('users.write'));
  protected readonly canReissueAccess = computed(() => this.auth.can('users.reset-password'));
  protected readonly canDelete = computed(() => this.auth.can('users.delete'));

  protected readonly isSelf = computed(() => {
    const authUser = this.auth.user();
    const currentUser = this.user();
    return !!authUser && !!currentUser && authUser.id === currentUser.id;
  });

  protected readonly isAdminUser = computed(() => this.user()?.roles.includes('Admin') ?? false);

  /**
   * Por que a exclusão está bloqueada, ou `null` quando ela é possível.
   *
   * O backend recusa nos mesmos casos, mas descobrir isso só depois de clicar em "Excluir"
   * e ler uma mensagem de erro é a pior forma de aprender uma regra. O motivo aparece antes,
   * junto da ação, com o caminho que resta.
   */
  protected readonly deleteBlocker = computed<string | null>(() => {
    if (!this.canDelete()) {
      return 'Excluir usuários não faz parte do seu acesso.';
    }

    if (this.isSelf()) {
      return 'Não é possível excluir a própria conta por aqui. Use Configurações para solicitar a exclusão.';
    }

    if (this.isAdminUser()) {
      return 'Contas com papel Admin não podem ser excluídas. Remova o papel Admin antes, ou desative o acesso.';
    }

    return null;
  });

  protected readonly canDeleteUser = computed(() => this.deleteBlocker() === null);

  /**
   * Desativar o último admin ativo é recusado pelo backend. Aqui a tela não tenta adivinhar
   * quantos admins existem — contar no cliente daria uma resposta que envelhece entre o
   * carregamento e o clique. Ela apenas avisa que a regra existe, e o backend decide.
   */
  protected readonly deactivateWarning = computed(() =>
    this.isAdminUser()
      ? ' Se esta for a última conta Admin ativa, a desativação é recusada: o CRM ficaria sem quem administra.'
      : '',
  );

  constructor() {
    this.load();
  }

  protected activate(): void {
    this.runAction(
      this.users.activate(this.id),
      'Usuário ativado',
      'O usuário voltou a acessar o CRM.',
      () => this.activateOpen.set(false),
    );
  }

  protected deactivate(): void {
    this.runAction(
      this.users.deactivate(this.id),
      'Usuário desativado',
      'O acesso foi bloqueado sem remover histórico.',
      () => this.deactivateOpen.set(false),
    );
  }

  protected deleteUser(): void {
    const blocker = this.deleteBlocker();
    if (blocker) {
      this.actionError.set(blocker);
      this.deleteOpen.set(false);
      return;
    }

    this.actionLoading.set(true);
    this.actionError.set('');

    // `map` antes do `catchError`: a exclusão responde `204 No Content`, e o `HttpClient`
    // emite `null` para corpo vazio — exatamente o que o `catchError` devolvia para sinalizar
    // falha. Sucesso e erro chegavam indistinguíveis, e o caso de sucesso caía no `return`
    // do erro: o usuário era apagado no servidor, mas a tela ficava parada no registro que
    // acabara de deixar de existir, sem aviso e sem voltar para a lista.
    this.users
      .delete(this.id)
      .pipe(
        map(() => true),
        catchError((error: unknown) => {
          this.actionError.set(
            toAdminErrors(error, [
              'Não foi possível excluir. O usuário pode estar vinculado a histórico operacional.',
            ])[0],
          );
          return of(false);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          this.deleteOpen.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((deleted) => {
        if (!deleted) return;
        this.toasts.success('Usuário excluído', 'O acesso e os papéis foram removidos.');
        void this.router.navigate(['/app/users']);
      });
  }

  protected resetPassword(): void {
    this.actionLoading.set(true);
    this.resetErrors.set([]);

    this.users
      .resetPassword(this.id)
      .pipe(
        catchError((error: unknown) => {
          this.resetErrors.set(
            toAdminErrors(error, ['Não foi possível enviar o link de redefinição.']),
          );
          return of(null);
        }),
        finalize(() => this.actionLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((invite) => {
        if (!invite) return;

        this.resetOpen.set(false);
        this.toasts.success(
          'Link enviado',
          `Enviamos um link de uso único para ${invite.email}. As sessões abertas foram encerradas.`,
        );
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.users
      .getById(this.id)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar o usuário.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((user) => {
        this.user.set(user);
        if (user) this.loadAccess();
      });
  }

  private loadAccess(): void {
    this.users
      .getAccess(this.id)
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((access) => this.access.set(access));

    if (!this.canReadHistory()) return;

    this.historyLoading.set(true);
    this.users
      .getAccessHistory(this.id)
      .pipe(
        catchError(() => of([] as readonly UserAccessEvent[])),
        finalize(() => this.historyLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((events) => this.historyEvents.set(events));
  }

  private runAction(
    request: ReturnType<AdminUsersService['activate']>,
    title: string,
    message: string,
    close: () => void,
  ): void {
    this.actionLoading.set(true);
    this.actionError.set('');

    request
      .pipe(
        catchError((error: unknown) => {
          this.actionError.set(
            toAdminErrors(error, [
              'Não foi possível concluir a ação. Verifique permissões e regras administrativas.',
            ])[0],
          );
          return of(null);
        }),
        finalize(() => {
          this.actionLoading.set(false);
          close();
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((user) => {
        if (!user) return;

        this.user.set(user);
        // Ativar ou desativar muda o acesso efetivo; deixar o painel no estado anterior
        // mostraria permissões que a conta acabou de perder.
        this.loadAccess();
        this.toasts.success(title, message);
      });
  }
}

function toAdminErrors(error: unknown, fallback: readonly string[]): readonly string[] {
  const normalized = normalizeApiError(error);
  const fieldErrors = normalized.fieldErrors.map((item) => item.message).filter(Boolean);

  if (fieldErrors.length) return fieldErrors;
  if (normalized.message && normalized.message !== 'Validation failed') return [normalized.message];
  return fallback;
}
