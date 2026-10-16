import { Component, Input } from '@angular/core';

import { DateTimePipe } from '@shared/pipes/date-time.pipe';

@Component({
  selector: 'app-date-time-value',
  imports: [DateTimePipe],
  templateUrl: './date-time-value.html',
  styleUrl: './value.scss',
})
export class DateTimeValue {
  @Input() value: string | Date | null | undefined = null;
}
