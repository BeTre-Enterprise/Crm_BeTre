import { Component, Input } from '@angular/core';

export type EntityAvatarSize = 'sm' | 'md';

export type EntityAvatarTone =
  | 'brand'
  | 'success'
  | 'info'
  | 'warning'
  | 'muted'
  | 'danger'
  | 'task'
  | 'done'
  | 'call'
  | 'meeting'
  | 'overdue'
  | string
  | number
  | null
  | undefined;

@Component({
  selector: 'app-entity-avatar',
  templateUrl: './entity-avatar.html',
  styleUrl: './entity-avatar.scss',
})
export class EntityAvatar {
  @Input() initials = '';
  @Input() label: string | null | undefined = '';
  @Input() tone: EntityAvatarTone = null;
  @Input() size: EntityAvatarSize = 'sm';

  protected get normalizedInitials(): string {
    return this.initials?.trim().slice(0, 3).toUpperCase() ?? '';
  }

  protected get resolvedLabel(): string {
    return this.label?.trim() || 'Sem identificação';
  }

  protected get resolvedTone(): string | null {
    if (this.tone === null || this.tone === undefined || this.tone === '') {
      return null;
    }

    return String(this.tone);
  }
}