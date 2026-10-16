import { Component, Input } from '@angular/core';

import type { CompanyDto } from '../../models/companies.models';

@Component({
  selector: 'app-company-summary',
  templateUrl: './company-summary.html',
  styleUrl: './company-summary.scss',
})
export class CompanySummary {
  @Input({ required: true }) company!: CompanyDto;
  @Input() ownerLabel = 'Sem responsável';
}
