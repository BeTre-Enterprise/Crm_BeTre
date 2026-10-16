import { Component, Input } from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import type { LaborRoleDto } from '../../models/estimates.models';
import { EmptyState } from '@shared/ui/states/empty-state';
import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { SelectField, type SelectOption } from '@shared/ui/forms/select-field/select-field';

type LineGroup = FormGroup<{
  laborRoleId: FormControl<string>;
  description: FormControl<string>;
  hours: FormControl<number | null>;
}>;

@Component({
  selector: 'app-estimate-lines-editor',
  imports: [
    EmptyState,
    InlineMessage,
    ReactiveFormsModule,
    RouterLink,
    SelectField,
    TextField,
  ],
  templateUrl: './estimate-lines-editor.html',
  styleUrl: './estimate-lines-editor.scss',
})
export class EstimateLinesEditor {
  @Input({ required: true }) lines!: FormArray<LineGroup>;
  @Input() laborRoles: readonly LaborRoleDto[] = [];

  /** Metodo, e nao computed: `laborRoles` chega por @Input classico, sem signal. */
  protected laborRoleOptions(): readonly SelectOption[] {
    return this.laborRoles.map((role) => ({
      value: role.id ?? '',
      label: `${role.name}${role.level ? ` - ${role.level}` : ''}`,
    }));
  }
  @Input() readonlyMode = false;

  addLine(): void {
    this.lines.push(
      new FormGroup({
        laborRoleId: new FormControl('', { nonNullable: true }),
        description: new FormControl('', { nonNullable: true }),
        hours: new FormControl<number | null>(null),
      }),
    );
  }

  removeLine(index: number): void {
    this.lines.removeAt(index);
  }
}
