import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-form-error-summary',
  templateUrl: './form-error-summary.html',
  styleUrl: './form-error-summary.scss',
})
export class FormErrorSummary {
  @Input() title = 'Revise os campos destacados';
  @Input() errors: readonly string[] | null = [];
}
