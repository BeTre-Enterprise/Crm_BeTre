import { Component, effect, forwardRef, inject, input } from '@angular/core';
import {
  ControlValueAccessor,
  FormControl,
  FormGroup,
  NG_VALUE_ACCESSOR,
  ReactiveFormsModule,
} from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { distinctUntilChanged, take } from 'rxjs';

import { CompanySelect } from '@features/companies/components/company-select/company-select';
import { ContactSelect } from '@features/contacts/components/contact-select/contact-select';
import { ContactsService } from '@features/contacts/services/contacts.service';
import { OpportunitySelect } from '@features/opportunities/components/opportunity-select/opportunity-select';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { LeadsService } from '@features/leads/services/leads.service';

import { LeadSelect } from '../lead-select/lead-select';
import type { EntityLinkValue } from '../../models/activities.models';

@Component({
  selector: 'app-entity-link-picker',
  imports: [CompanySelect, ContactSelect, LeadSelect, OpportunitySelect, ReactiveFormsModule],
  templateUrl: './entity-link-picker.html',
  styleUrl: './entity-link-picker.scss',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => EntityLinkPicker), multi: true },
  ],
})
export class EntityLinkPicker implements ControlValueAccessor {
  private readonly contacts = inject(ContactsService);
  private readonly opportunities = inject(OpportunitiesService);
  private readonly leads = inject(LeadsService);

  protected readonly form = new FormGroup({
    leadId: new FormControl('', { nonNullable: true }),
    companyId: new FormControl('', { nonNullable: true }),
    contactId: new FormControl('', { nonNullable: true }),
    opportunityId: new FormControl('', { nonNullable: true }),
  });
  readonly initialValue = input<EntityLinkValue | null>(null);

  protected disabled = false;
  private onChange: (value: EntityLinkValue) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  constructor() {
    effect(() => this.applyValue(this.initialValue()));
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.emit());
    this.form.controls.companyId.valueChanges
      .pipe(distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((companyId) => this.reconcileCompany(companyId));
    this.form.controls.contactId.valueChanges
      .pipe(distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((contactId) => this.applyContactContext(contactId));
    this.form.controls.opportunityId.valueChanges
      .pipe(distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((opportunityId) => this.applyOpportunityContext(opportunityId));
    this.form.controls.leadId.valueChanges
      .pipe(distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((leadId) => this.applyLeadContext(leadId));
  }

  writeValue(value: EntityLinkValue | null): void {
    this.applyValue(value);
  }

  private applyValue(value: EntityLinkValue | null): void {
    this.form.patchValue(
      {
        leadId: value?.leadId ?? '',
        companyId: value?.companyId ?? '',
        contactId: value?.contactId ?? '',
        opportunityId: value?.opportunityId ?? '',
      },
      { emitEvent: false },
    );
  }

  registerOnChange(fn: (value: EntityLinkValue) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
    if (isDisabled) this.form.disable({ emitEvent: false });
    else this.form.enable({ emitEvent: false });
  }

  protected blur(): void {
    this.onTouched();
  }

  private emit(): void {
    this.onChange(this.form.getRawValue());
  }

  private reconcileCompany(companyId: string): void {
    const contactId = this.form.controls.contactId.value;
    if (contactId) {
      this.contacts
        .getById(contactId)
        .pipe(take(1))
        .subscribe({
          next: (contact) => {
            if (companyId && contact.companyId !== companyId) {
              this.form.controls.contactId.setValue('');
            }
          },
          error: () => this.form.controls.contactId.setValue(''),
        });
    }

    const opportunityId = this.form.controls.opportunityId.value;
    if (opportunityId) {
      this.opportunities
        .getById(opportunityId)
        .pipe(take(1))
        .subscribe({
          next: (opportunity) => {
            if (companyId && opportunity.companyId !== companyId) {
              this.form.controls.opportunityId.setValue('');
            }
          },
          error: () => this.form.controls.opportunityId.setValue(''),
        });
    }
  }

  private applyContactContext(contactId: string): void {
    if (!contactId) return;

    this.contacts
      .getById(contactId)
      .pipe(take(1))
      .subscribe({
        next: (contact) => {
          if (contact.companyId && contact.companyId !== this.form.controls.companyId.value) {
            this.form.controls.companyId.setValue(contact.companyId);
          }
        },
        error: () => undefined,
      });
  }

  private applyOpportunityContext(opportunityId: string): void {
    if (!opportunityId) return;

    this.opportunities
      .getById(opportunityId)
      .pipe(take(1))
      .subscribe({
        next: (opportunity) => {
          this.form.patchValue({
            companyId: opportunity.companyId ?? '',
            contactId: opportunity.primaryContactId ?? '',
          });
        },
        error: () => undefined,
      });
  }

  private applyLeadContext(leadId: string): void {
    if (!leadId) return;

    this.leads
      .getById(leadId, false)
      .pipe(take(1))
      .subscribe({
        next: (lead) => {
          this.form.patchValue({
            companyId: lead.convertedCompanyId ?? this.form.controls.companyId.value,
            contactId: lead.convertedContactId ?? this.form.controls.contactId.value,
            opportunityId:
              lead.convertedOpportunityId ?? this.form.controls.opportunityId.value,
          });
        },
        error: () => undefined,
      });
  }
}
