import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { FilterBar } from '@shared/ui/filter-bar/filter-bar';

@Component({
  imports: [FilterBar],
  template: `
    <app-filter-bar (submitted)="submitted = true" (cleared)="cleared = true">
      <label>
        Busca
        <input />
      </label>
    </app-filter-bar>
  `,
})
class FilterBarHost {
  submitted = false;
  cleared = false;
}

describe('FilterBar', () => {
  let fixture: ComponentFixture<FilterBarHost>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FilterBarHost],
    }).compileComponents();

    fixture = TestBed.createComponent(FilterBarHost);
    fixture.detectChanges();
  });

  it('should emit submit and clear actions', () => {
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');

    buttons[0]?.click();
    buttons[1]?.click();

    expect(fixture.componentInstance.submitted).toBe(true);
    expect(fixture.componentInstance.cleared).toBe(true);
  });

  it('should expose accessible action labels', () => {
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');

    expect(buttons[0]?.getAttribute('aria-label')).toBe('Limpar filtros');
    expect(buttons[1]?.getAttribute('aria-label')).toBe('Aplicar filtros');
  });
});
