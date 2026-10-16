import { Component, EventEmitter, Input, Output, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

export interface ProposalRejectDialogResult {
  reason: string;
  markOpportunityAsLost: boolean;
}

@Component({
  selector: 'app-reject-proposal-dialog',
  imports: [FormsModule, OverlayHost, TextareaField],
  templateUrl: './reject-proposal-dialog.html',
  styleUrl: '../proposal-dialog.scss',
})
export class RejectProposalDialog {
  @Input() open = false;
  @Output() cancelled = new EventEmitter<void>();
  @Output() confirmed = new EventEmitter<ProposalRejectDialogResult>();

  protected readonly reason = signal('');
  protected readonly markOpportunityAsLost = signal(false);
  protected readonly touched = signal(false);

  protected readonly reasonError = computed(() =>
    this.touched() && !this.reason().trim() ? 'Informe o motivo da rejeição.' : null,
  );

  protected confirm(): void {
    this.touched.set(true);
    const reason = this.reason().trim();
    if (!reason) return;
    this.confirmed.emit({ reason, markOpportunityAsLost: this.markOpportunityAsLost() });
  }
}
