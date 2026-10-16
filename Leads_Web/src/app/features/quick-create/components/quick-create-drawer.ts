import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';

import { OverlayHost } from '@shared/ui/overlay/overlay-host';

import {
  QUICK_CREATE_LABEL,
  QuickCreateService,
  type QuickCreateKind,
} from '../quick-create.service';
import { CompanyQuickForm } from '../forms/company-quick-form';
import { ContactQuickForm } from '../forms/contact-quick-form';
import { ActivityQuickForm } from '../forms/activity-quick-form';
import { OpportunityQuickForm } from '../forms/opportunity-quick-form';

/**
 * A gaveta que hospeda o formulário rápido.
 *
 * Ela não sabe criar nada: escolhe qual formulário desenhar e cuida do que é comum a todos —
 * foco, `Escape`, e o que acontece depois de salvar. Cada formulário fala com o serviço da sua
 * entidade, exatamente como a página completa fala.
 *
 * Depois de salvar, a pessoa escolhe: **ficar** onde estava (a razão de existir da gaveta) ou
 * **abrir** o registro novo. Navegar sozinho seria decidir por ela e desfazer o trabalho de
 * quem estava no meio de outra coisa.
 */
@Component({
  selector: 'app-quick-create-drawer',
  imports: [
    ActivityQuickForm,
    CompanyQuickForm,
    ContactQuickForm,
    OpportunityQuickForm,
    OverlayHost,
  ],
  templateUrl: './quick-create-drawer.html',
  styleUrl: './quick-create-drawer.scss',
})
export class QuickCreateDrawer {
  private readonly router = inject(Router);
  protected readonly quickCreate = inject(QuickCreateService);

  protected readonly created = signal<{ label: string; url: string } | null>(null);

  protected readonly kind = computed<QuickCreateKind | null>(
    () => this.quickCreate.current()?.kind ?? null,
  );

  protected readonly context = computed(() => this.quickCreate.current()?.context ?? {});

  protected readonly title = computed(() => {
    const kind = this.kind();
    return kind ? `Novo(a) ${QUICK_CREATE_LABEL[kind].toLocaleLowerCase('pt-BR')}` : '';
  });

  protected onCreated(result: { label: string; url: string }): void {
    this.created.set(result);
  }

  protected openCreated(): void {
    const target = this.created();
    if (!target) return;
    void this.router.navigateByUrl(target.url);
    this.close();
  }

  protected close(): void {
    this.created.set(null);
    this.quickCreate.close();
  }
}
