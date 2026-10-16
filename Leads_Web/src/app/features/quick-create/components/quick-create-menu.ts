import { Component, ElementRef, HostListener, computed, inject, signal } from '@angular/core';

import { AuthService } from '@core/auth/auth.service';
import { can } from '@core/auth/capabilities';

import {
  QUICK_CREATE_CAPABILITY,
  QUICK_CREATE_LABEL,
  QuickCreateService,
  type QuickCreateKind,
} from '../quick-create.service';

/**
 * O botão `Criar` da barra lateral.
 *
 * Ele era um link fixo para `/app/leads/new`, com o rótulo genérico "Criar": prometia criar
 * qualquer coisa e criava exatamente uma. E prometia para todo mundo — quem não tem
 * `leads.write` clicava e caía em `/forbidden`, o que parece o sistema quebrado, não uma
 * permissão que a pessoa nunca teve.
 *
 * Agora é um menu do que **esta** sessão pode criar. Se sobra uma opção só, o botão vai direto
 * para ela: um menu de um item é um clique cobrado sem nada em troca. Se não sobra nenhuma, o
 * botão não existe.
 */
@Component({
  selector: 'app-quick-create-menu',
  templateUrl: './quick-create-menu.html',
  styleUrl: './quick-create-menu.scss',
})
export class QuickCreateMenu {
  private readonly auth = inject(AuthService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly quickCreate = inject(QuickCreateService);

  protected readonly open = signal(false);

  protected readonly available = computed<readonly QuickCreateKind[]>(() => {
    const user = this.auth.user();
    return (Object.keys(QUICK_CREATE_CAPABILITY) as QuickCreateKind[]).filter((kind) =>
      can(user, QUICK_CREATE_CAPABILITY[kind]),
    );
  });

  protected readonly single = computed<QuickCreateKind | null>(() => {
    const options = this.available();
    return options.length === 1 ? options[0] : null;
  });

  protected label(kind: QuickCreateKind): string {
    return QUICK_CREATE_LABEL[kind];
  }

  protected trigger(): void {
    const only = this.single();
    if (only) {
      this.quickCreate.open(only);
      return;
    }
    this.open.update((value) => !value);
  }

  protected choose(kind: QuickCreateKind): void {
    this.open.set(false);
    this.quickCreate.open(kind);
  }

  /**
   * Fecha ao clicar fora.
   *
   * A comparação é com o próprio elemento, e não com o nome da tag: um seletor de tag depende
   * de o componente ser sempre montado sob aquele nome, e quando não é — como no leito de
   * teste — o menu se fecha no mesmo clique que o abriu.
   */
  @HostListener('document:click', ['$event'])
  protected onDocumentClick(event: MouseEvent): void {
    if (!this.host.nativeElement.contains(event.target as Node)) this.open.set(false);
  }

  @HostListener('document:keydown.escape')
  protected onEscape(): void {
    this.open.set(false);
  }
}
