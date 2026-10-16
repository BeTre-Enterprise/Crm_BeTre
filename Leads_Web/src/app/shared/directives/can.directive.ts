import { Directive, effect, inject, Input, TemplateRef, ViewContainerRef } from '@angular/core';

import type { Capability } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';

/**
 * Renderiza o conteúdo apenas quando a sessão tem a capability.
 *
 * Substitui a antiga diretiva por papel. Papel responde "quem é você"; a interface precisa
 * saber "esta pessoa pode executar **esta ação**?" — e as duas perguntas deixaram de ter a
 * mesma resposta quando as permissões passaram a ser por capability. Um template que
 * escreve `'canWrite'` decide sozinho o que "escrever" significa, e erra assim que uma ação
 * ganha permissão própria.
 *
 * **Não é autorização.** É reflexo: serve para não oferecer uma ação que vai falhar. O
 * backend recusa a chamada de qualquer forma.
 *
 * `appCanElse` recebe o template do estado somente-leitura. Preferir isso a esconder
 * quando o contexto continua fazendo sentido sem a ação: sumir com um bloco inteiro faz o
 * usuário procurar o que não existe.
 *
 * ```html
 * <button *appCan="'opportunities.write'; else readonly">Editar</button>
 * <ng-template #readonly><span class="ui-hint">Somente leitura</span></ng-template>
 * ```
 */
@Directive({
  selector: '[appCan]',
})
export class CanDirective {
  private readonly auth = inject(AuthService);
  private readonly templateRef = inject(TemplateRef<unknown>);
  private readonly viewContainer = inject(ViewContainerRef);

  private required: readonly Capability[] = [];
  private elseTemplate: TemplateRef<unknown> | null = null;
  private rendered: 'allowed' | 'denied' | null = null;

  constructor() {
    effect(() => {
      // Ler o usuário aqui é o que reavalia a diretiva quando a sessão muda: renovar o
      // token com papéis diferentes precisa refletir na tela sem recarregar a página.
      this.auth.user();
      this.updateView(true);
    });
  }

  @Input()
  set appCan(value: Capability | readonly Capability[] | null) {
    this.required = value ? (Array.isArray(value) ? value : [value as Capability]) : [];
    this.updateView();
  }

  @Input()
  set appCanElse(template: TemplateRef<unknown> | null) {
    this.elseTemplate = template;
    this.updateView(true);
  }

  private updateView(force = false): void {
    const allowed = this.required.length > 0 && this.auth.canAll(this.required);
    const next = allowed ? 'allowed' : 'denied';

    if (!force && this.rendered === next) return;

    this.viewContainer.clear();
    this.rendered = next;

    if (allowed) {
      this.viewContainer.createEmbeddedView(this.templateRef);
      return;
    }

    if (this.elseTemplate) {
      this.viewContainer.createEmbeddedView(this.elseTemplate);
    }
  }
}
