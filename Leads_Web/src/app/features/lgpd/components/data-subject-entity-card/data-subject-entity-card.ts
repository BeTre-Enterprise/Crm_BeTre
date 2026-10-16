import { KeyValuePipe } from '@angular/common';
import { Component, Input } from '@angular/core';

import { DateTimeValue } from '@shared/ui/value/date-time-value';

import type { LgpdDataSubjectEntity } from '../../models/lgpd.models';

@Component({
  selector: 'app-data-subject-entity-card',
  imports: [DateTimeValue, KeyValuePipe],
  templateUrl: './data-subject-entity-card.html',
  styleUrl: './data-subject-entity-card.scss',
})
export class DataSubjectEntityCard {
  @Input({ required: true }) entity!: LgpdDataSubjectEntity;
}
