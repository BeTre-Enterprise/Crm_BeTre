import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';

import type { ProposalSendRequest } from '../../models/proposals.models';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

@Component({
  selector: 'app-send-proposal-dialog',
  imports: [FormsModule, OverlayHost, TextareaField],
  templateUrl: './send-proposal-dialog.html',
  styleUrl: '../proposal-dialog.scss',
})
export class SendProposalDialog {
  @Input() open = false;
  @Input() availableEmails: readonly string[] = [];
  @Output() cancelled = new EventEmitter<void>();
  @Output() confirmed = new EventEmitter<ProposalSendRequest>();

  protected sendEmail = true;
  protected manualEmails = '';
  protected readonly selectedEmails = new Set<string>();

  protected toggleEmail(email: string, selected: boolean): void {
    if (selected) this.selectedEmails.add(email);
    else this.selectedEmails.delete(email);
  }

  protected confirm(): void {
    const manual = this.manualEmails
      .split(/[\n,;]+/)
      .map((email) => email.trim())
      .filter(Boolean);
    const recipients = [...this.selectedEmails, ...manual].filter(
      (email, index, all) =>
        all.findIndex((item) => item.toLowerCase() === email.toLowerCase()) === index,
    );
    this.confirmed.emit({ sendEmail: this.sendEmail, recipients });
  }
}
