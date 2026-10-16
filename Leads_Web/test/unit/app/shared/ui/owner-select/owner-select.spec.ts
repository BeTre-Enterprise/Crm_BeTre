import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Subject } from 'rxjs';

import { UsersLookupService, type OwnerOption } from '@core/users/users-lookup.service';

import { OwnerSelect } from '@shared/ui/owner-select/owner-select';

@Component({
  imports: [OwnerSelect, ReactiveFormsModule],
  template: `
    <form [formGroup]="form">
      <app-owner-select formControlName="ownerUserId"></app-owner-select>
    </form>
  `,
})
class OwnerSelectHost {
  readonly form = new FormGroup({
    ownerUserId: new FormControl('owner-1', { nonNullable: true }),
  });
}

describe('OwnerSelect', () => {
  let fixture: ComponentFixture<OwnerSelectHost>;
  let ownerOptions$: Subject<readonly OwnerOption[]>;

  beforeEach(async () => {
    ownerOptions$ = new Subject<readonly OwnerOption[]>();

    await TestBed.configureTestingModule({
      imports: [OwnerSelectHost],
      providers: [
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () => ownerOptions$.asObservable(),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(OwnerSelectHost);
    fixture.detectChanges();
  });

  it('should keep the current owner selected after async options load', () => {
    ownerOptions$.next([
      { id: 'owner-1', label: 'Maria Comercial', email: 'maria@betre.local', roles: [] },
    ]);
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('.listbox__trigger') as HTMLButtonElement;
    expect(trigger.textContent).toContain('Maria Comercial');

    trigger.click();
    fixture.detectChanges();

    const selected = fixture.nativeElement.querySelector('[role="option"][aria-selected="true"]');
    expect(selected?.textContent).toContain('Maria Comercial');
  });
});
