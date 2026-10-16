import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink } from '@angular/router';

export type ActionButtonTone = 'brand' | 'neutral' | 'success' | 'danger';
export type ActionButtonVariant = 'button' | 'table-link';

@Component({
  selector: 'app-action-button',
  imports: [RouterLink],
  templateUrl: './action-button.html',
  styleUrl: './action-button.scss',
})
export class ActionButton {
  @Input() link: string | readonly unknown[] | null = null;
  @Input() ariaLabel = '';
  @Input() label = '';
  @Input() tone: ActionButtonTone = 'brand';
  @Input() variant: ActionButtonVariant = 'button';
  @Input() type: 'button' | 'submit' = 'button';
  @Input() disabled = false;

  @Output() readonly pressed = new EventEmitter<MouseEvent>();

  protected get hasLink(): boolean {
    return !!this.link;
  }

  protected get resolvedAriaLabel(): string | null {
    return this.ariaLabel || this.label || null;
  }
}