import { Component, EventEmitter, Input, Output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { OpportunityStageSelect } from '../opportunity-stage-select/opportunity-stage-select';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { OverlayHost } from '@shared/ui/overlay/overlay-host';

@Component({
  selector: 'app-move-stage-dialog',
  imports: [FormsModule, OpportunityStageSelect, OverlayHost, TextareaField],
  templateUrl: './move-stage-dialog.html',
  styleUrl: '../opportunity-dialog.scss',
})
export class MoveStageDialog {
  @Input() open = false;
  @Input() currentStageId: string | null | undefined = null;
  @Output() cancelled = new EventEmitter<void>();
  @Output() confirmed = new EventEmitter<{ stageId: string; reason: string | null }>();

  protected readonly stageId = signal('');
  protected readonly reason = signal('');

  protected confirm(): void {
    if (this.stageId()) {
      this.confirmed.emit({ stageId: this.stageId(), reason: this.reason().trim() || null });
    }
  }
}
