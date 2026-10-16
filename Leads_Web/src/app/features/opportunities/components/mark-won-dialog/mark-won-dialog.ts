import { Component, EventEmitter, Input, Output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import { MoneyInput } from '@shared/ui/money-input/money-input';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

@Component({
  selector: 'app-mark-won-dialog',
  imports: [FormField, FormsModule, MoneyInput, OverlayHost],
  templateUrl: './mark-won-dialog.html',
  styleUrl: '../opportunity-dialog.scss',
})
export class MarkWonDialog {
  @Input() open = false;
  @Input() expectedValue: number | null | undefined = null;
  @Output() cancelled = new EventEmitter<void>();
  @Output() confirmed = new EventEmitter<number | null>();
  protected readonly wonValue = signal<number | null>(null);
  protected confirm(): void {
    this.confirmed.emit(this.wonValue() ?? this.expectedValue ?? null);
  }
}
