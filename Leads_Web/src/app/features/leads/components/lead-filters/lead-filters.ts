import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';

import type { LeadStatus } from '@core/api/generated';
import { FilterBar } from '@shared/ui/filter-bar/filter-bar';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { OwnerSelect } from '@shared/ui/owner-select/owner-select';

import { LEAD_STATUS_OPTIONS } from '../../models/leads.models';
import { DateField } from '@shared/ui/forms/date-field/date-field';

export type LeadFiltersForm = FormGroup<{
  status: FormControl<LeadStatus | ''>;
  from: FormControl<string>;
  to: FormControl<string>;
  source: FormControl<string>;
  service: FormControl<string>;
  company: FormControl<string>;
  ownerId: FormControl<string>;
}>;

@Component({
  selector: 'app-lead-filters',
  imports: [DateField, FilterBar, OwnerSelect, ReactiveFormsModule, SelectField, TextField],
  templateUrl: './lead-filters.html',
  styleUrl: './lead-filters.scss',
})
export class LeadFilters {
  @Input({ required: true }) form!: LeadFiltersForm;
  @Input() showOwner = false;
  @Output() readonly submitted = new EventEmitter<void>();
  @Output() readonly cleared = new EventEmitter<void>();

  protected readonly statusOptions: readonly SelectOption[] = LEAD_STATUS_OPTIONS.map((status) => ({
    value: status,
    label: this.statusLabel(status),
  }));

  protected statusLabel(status: LeadStatus): string {
    switch (status) {
      case 'Created':
        return 'Novo';
      case 'Emailed':
        return 'Em contato';
      case 'Processed':
        return 'Qualificado';
      case 'Discarded':
        return 'Desqualificado';
      default:
        return status;
    }
  }
}
