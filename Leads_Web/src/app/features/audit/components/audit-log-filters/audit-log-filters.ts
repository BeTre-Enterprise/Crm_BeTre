import {
  Component,
  EventEmitter,
  Input,
  OnChanges,
  Output,
  SimpleChanges,
  inject,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';

import { FilterBar } from '@shared/ui/filter-bar/filter-bar';

import type { AuditLogFilters } from '../../models/audit-logs.models';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { DateField } from '@shared/ui/forms/date-field/date-field';

@Component({
  selector: 'app-audit-log-filters',
  imports: [DateField, FilterBar, ReactiveFormsModule, TextField],
  templateUrl: './audit-log-filters.html',
  styleUrl: './audit-log-filters.scss',
})
export class AuditLogFiltersComponent implements OnChanges {
  private readonly fb = inject(FormBuilder);

  @Input() filters: AuditLogFilters = {};

  @Output() readonly submitted = new EventEmitter<AuditLogFilters>();
  @Output() readonly cleared = new EventEmitter<void>();

  protected readonly form = this.fb.group({
    from: [''],
    to: [''],
    actorUserId: [''],
    entityType: [''],
    entityId: [''],
    action: [''],
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (!changes['filters']) return;

    this.form.patchValue(
      {
        from: dateOnly(this.filters.from),
        to: dateOnly(this.filters.to),
        actorUserId: this.filters.actorUserId ?? '',
        entityType: this.filters.entityType ?? '',
        entityId: this.filters.entityId ?? '',
        action: this.filters.action ?? '',
      },
      { emitEvent: false },
    );
  }

  protected submit(): void {
    const value = this.form.getRawValue();
    this.submitted.emit({
      from: value.from || null,
      to: value.to || null,
      actorUserId: value.actorUserId || null,
      entityType: value.entityType || null,
      entityId: value.entityId || null,
      action: value.action || null,
    });
  }

  protected clear(): void {
    this.form.reset({
      from: '',
      to: '',
      actorUserId: '',
      entityType: '',
      entityId: '',
      action: '',
    });
    this.cleared.emit();
  }
}

function dateOnly(value?: string | null): string {
  return value ? value.slice(0, 10) : '';
}
