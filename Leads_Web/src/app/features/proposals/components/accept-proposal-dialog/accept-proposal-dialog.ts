import { Component, EventEmitter, Input, Output } from '@angular/core';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

@Component({
  imports: [OverlayHost],
  selector: 'app-accept-proposal-dialog',
  templateUrl: './accept-proposal-dialog.html',
  styleUrl: '../proposal-dialog.scss',
})
export class AcceptProposalDialog {
  @Input() open = false;
  @Output() cancelled = new EventEmitter<void>();
  @Output() confirmed = new EventEmitter<void>();
}
