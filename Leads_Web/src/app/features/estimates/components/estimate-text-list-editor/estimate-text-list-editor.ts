import { Component, Input } from '@angular/core';
import { FormArray, FormControl, ReactiveFormsModule } from '@angular/forms';
import { FormField } from '@shared/ui/forms/form-field/form-field';

@Component({
  selector: 'app-estimate-text-list-editor',
  imports: [FormField, ReactiveFormsModule],
  templateUrl: './estimate-text-list-editor.html',
  styleUrl: './estimate-text-list-editor.scss',
})
export class EstimateTextListEditor {
  @Input({ required: true }) title = '';
  @Input() eyebrow = '';
  @Input() emptyMessage = 'Nenhum item informado.';
  @Input({ required: true }) items!: FormArray<FormControl<string>>;
  @Input() readonlyMode = false;

  addItem(): void {
    this.items.push(new FormControl('', { nonNullable: true }));
  }

  removeItem(index: number): void {
    this.items.removeAt(index);
  }
}
