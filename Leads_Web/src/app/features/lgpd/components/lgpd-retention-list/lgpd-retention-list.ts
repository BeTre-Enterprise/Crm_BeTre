import { Component, Input } from '@angular/core';

import { EmptyState } from '@shared/ui/states/empty-state';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

import {
  retentionActionLabel,
  retentionLabel,
  type LgpdRetentionPolicy,
} from '../../models/lgpd.models';

@Component({
  selector: 'app-lgpd-retention-list',
  imports: [EmptyState, StatusPill],
  templateUrl: './lgpd-retention-list.html',
  styleUrl: './lgpd-retention-list.scss',
})
export class LgpdRetentionList {
  @Input() policies: readonly LgpdRetentionPolicy[] = [];

  protected label(policy: LgpdRetentionPolicy): string {
    return retentionLabel(policy);
  }

  protected actionLabel(policy: LgpdRetentionPolicy): string {
    return retentionActionLabel(policy.action);
  }
}
