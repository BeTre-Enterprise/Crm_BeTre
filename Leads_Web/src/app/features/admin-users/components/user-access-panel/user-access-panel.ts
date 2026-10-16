import { Component, computed, input } from '@angular/core';

import {
  groupGrantedCapabilities,
  CAPABILITY_LABELS,
  scopeLabel,
} from '@core/auth/capability-catalog';

import { roleLabel, type UserAccess } from '../../models/admin-users.models';

/**
 * Acesso efetivo da conta: os papéis e o que eles concedem, ação por ação.
 *
 * A tela existe para responder uma pergunta que o papel sozinho não responde. "Gestor
 * comercial" não diz se a pessoa aprova estimativa, apaga oportunidade dos outros ou lê a
 * auditoria — e é essa a decisão que o administrador toma ao conceder o papel. As
 * capabilities vêm da matriz do backend, não de uma cópia mantida aqui.
 */
@Component({
  selector: 'app-user-access-panel',
  imports: [],
  templateUrl: './user-access-panel.html',
  styleUrl: './user-access-panel.scss',
})
export class UserAccessPanel {
  readonly access = input.required<UserAccess>();

  protected readonly roleLabel = roleLabel;
  protected readonly capabilityLabel = (name: string) =>
    CAPABILITY_LABELS[name as keyof typeof CAPABILITY_LABELS] ?? name;

  protected readonly groups = computed(() => groupGrantedCapabilities(this.access().capabilities));

  protected readonly total = computed(() => Object.keys(this.access().capabilities).length);

  protected scopeFor(capability: string): string | null {
    const scope = this.access().capabilities[capability as keyof UserAccess['capabilities']];
    return scope ? scopeLabel(scope) : null;
  }
}
