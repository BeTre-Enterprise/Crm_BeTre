import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import type { LaborRoleDto, LaborRoleUpsertRequest } from '../../models/rate-card.models';
import { FormErrorSummary } from '@shared/ui/form-error-summary/form-error-summary';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';
import { TextField } from '@shared/ui/forms/text-field/text-field';

@Component({
  selector: 'app-labor-role-form',
  imports: [FormErrorSummary, ReactiveFormsModule, SelectField, TextField, TextareaField],
  templateUrl: './labor-role-form.html',
  styleUrl: './labor-role-form.scss',
})
export class LaborRoleForm implements OnChanges {
  @Input() role: LaborRoleDto | null = null;
  @Input() saving = false;
  @Input() apiErrors: readonly string[] = [];

  @Output() readonly submitted = new EventEmitter<LaborRoleUpsertRequest>();
  @Output() readonly cancelled = new EventEmitter<void>();

  protected readonly seniorityLevels = ['Júnior', 'Pleno', 'Sênior', 'Especialista', 'Tech Lead'];

  protected readonly seniorityOptions: readonly SelectOption[] = this.seniorityLevels.map(
    (level) => ({ value: level, label: level }),
  );

  protected readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(160)],
    }),
    level: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(80)],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(2000)],
    }),
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['role'] && this.role) {
      this.form.patchValue({
        name: this.role.name ?? '',
        level: this.normalizeLevel(this.role.level),
        description: this.role.description ?? '',
      });
    }
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.submitted.emit({
      name: raw.name.trim(),
      level: raw.level.trim() || null,
      description: raw.description.trim() || null,
    });
  }

  private normalizeLevel(value: string | null | undefined): string {
    const normalized = value?.trim();
    if (!normalized) return '';

    if (normalized.toLowerCase() === 'junior') return 'Júnior';
    if (normalized.toLowerCase() === 'senior') return 'Sênior';

    return this.seniorityLevels.includes(normalized) ? normalized : '';
  }
}
