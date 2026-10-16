import { Component, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-owner-avatar',
  imports: [RouterLink],
  templateUrl: './owner-avatar.html',
  styleUrl: './owner-avatar.scss',
})
export class OwnerAvatar {
  readonly ownerId = input<string | null | undefined>(null);
  readonly label = input<string | null | undefined>(null);
  readonly initials = input<string | null | undefined>(null);
  readonly email = input<string | null | undefined>(null);
  readonly roles = input<readonly string[] | null | undefined>([]);
  readonly emptyLabel = input('Sem responsável');
  readonly floatingTooltip = input(false);

  protected readonly tooltipLeft = signal(0);
  protected readonly tooltipTop = signal(0);

  protected positionTooltip(event: Event): void {
    if (!this.floatingTooltip() || typeof window === 'undefined') return;

    const trigger = event.currentTarget as HTMLElement;
    const rect = trigger.getBoundingClientRect();
    const tooltipWidth = Math.min(240, window.innerWidth - 16);
    const tooltipHeight = 156;
    const gap = 10;
    const left =
      rect.left >= tooltipWidth + gap
        ? rect.left - tooltipWidth - gap
        : Math.min(rect.right + gap, window.innerWidth - tooltipWidth - 8);

    const preferredTop = rect.bottom + gap;
    const top =
      preferredTop + tooltipHeight <= window.innerHeight - 8
        ? preferredTop
        : Math.max(8, rect.top - tooltipHeight - gap);

    this.tooltipLeft.set(Math.max(8, left));
    this.tooltipTop.set(top);
    const tooltip = trigger.querySelector<HTMLElement>('.owner-tooltip');
    if (tooltip && 'showPopover' in tooltip && !tooltip.matches(':popover-open')) {
      tooltip.showPopover();
    }
  }

  protected hideTooltip(event: Event): void {
    if (!this.floatingTooltip()) return;

    const tooltip = (event.currentTarget as HTMLElement).querySelector<HTMLElement>('.owner-tooltip');
    if (tooltip && 'hidePopover' in tooltip && tooltip.matches(':popover-open')) {
      tooltip.hidePopover();
    }
  }

  protected hasOwner(): boolean {
    return !!this.displayInitials();
  }

  protected canOpenOwner(): boolean {
    return !!this.ownerId();
  }

  protected ownerRoute(): readonly unknown[] {
    return ['/app/users', this.ownerId()];
  }

  protected title(): string {
    return this.ownerName();
  }

  protected ownerName(): string {
    const label = this.label()?.split('(')[0]?.trim();

    if (label && label !== this.emptyLabel() && label !== 'Responsável não encontrado') {
      return label;
    }

    return this.ownerId() ? `Usuário ${this.ownerId()}` : this.emptyLabel();
  }

  protected ownerEmail(): string {
    return this.email()?.trim() || 'E-mail não informado';
  }

  protected ownerRolesLabel(): string {
    const roles = this.roles()?.filter(Boolean) ?? [];

    return roles.length ? roles.join(', ') : 'Papéis não informados';
  }

  protected displayInitials(): string {
    const explicitInitials = this.initials()?.trim();

    if (explicitInitials) {
      return explicitInitials;
    }

    const label = this.label()?.split('(')[0]?.trim();

    if (!label || label === this.emptyLabel()) {
      return '';
    }

    if (label === 'Responsável não encontrado') {
      return this.ownerId() ? '?' : '';
    }

    const parts = label.split(/\s+/).filter(Boolean);

    return `${parts[0]?.[0] ?? ''}${parts.at(-1)?.[0] ?? ''}`.toUpperCase();
  }
}
