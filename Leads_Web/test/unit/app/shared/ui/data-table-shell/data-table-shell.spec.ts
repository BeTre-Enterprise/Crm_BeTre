import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DataTableShell, type DataTableSort } from '@shared/ui/data-table-shell/data-table-shell';
import { SortableHeader } from '@shared/ui/data-table-shell/sortable-header/sortable-header';

@Component({
  imports: [DataTableShell, SortableHeader],
  template: `
    <app-data-table-shell
      [loading]="loading()"
      [empty]="empty()"
      [filtered]="filtered()"
      [totalItems]="totalItems"
      [page]="page"
      [pageSize]="pageSize"
      [sortBy]="sortBy()"
      [sortDir]="sortDir()"
      (pageChange)="pageChanged = $event"
      (sortChange)="sortChanged = $event"
    >
      <button no-results-actions type="button">Limpar filtros</button>

      <table table>
        <thead>
          <tr>
            <th
              app-sortable-header
              column="name"
              [sortBy]="sortBy()"
              [sortDir]="sortDir()"
              (sortChange)="sortChanged = $event"
            >
              Empresa
            </th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <td data-label="Empresa">Empresa BeTre</td>
          </tr>
        </tbody>
      </table>
    </app-data-table-shell>
  `,
})
class DataTableHost {


  readonly loading = signal(false);
  readonly empty = signal(false);
  readonly filtered = signal(false);
  readonly sortBy = signal('');
  readonly sortDir = signal<'asc' | 'desc'>('asc');
  totalItems: number | null = 40;
  page = 1;
  pageSize = 20;
  pageChanged: number | null = null;
  sortChanged: DataTableSort | null = null;
}

describe('DataTableShell', () => {
  let fixture: ComponentFixture<DataTableHost>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DataTableHost],
    }).compileComponents();

    fixture = TestBed.createComponent(DataTableHost);
  });

  it('should render projected table data', () => {
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Empresa BeTre');
    expect(compiled.textContent).toContain('1-20 de 40');
    expect(compiled.querySelector('.data-table-shell')?.getAttribute('aria-busy')).toBe('false');
    expect(compiled.querySelector('.data-table-shell__table')?.getAttribute('role')).toBe('region');
  });

  it('should render empty state', () => {
    fixture.componentInstance.empty.set(true);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Nenhum registro encontrado',
    );
  });

  it('should tell apart having no records from having no results', () => {


    fixture.componentInstance.empty.set(true);
    fixture.componentInstance.filtered.set(true);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Nenhum resultado para estes filtros');
    expect(compiled.textContent).not.toContain('Nenhum registro encontrado');
    expect(compiled.textContent).toContain('Limpar filtros');
  });

  it('should render a skeleton while loading', () => {
    fixture.componentInstance.loading.set(true);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;


    expect(compiled.querySelectorAll('app-skeleton').length).toBeGreaterThan(0);
    expect(compiled.querySelector('.data-table-shell')?.getAttribute('aria-busy')).toBe('true');
    expect(compiled.textContent).toContain('Carregando registros');
  });

  it('should announce which page is on screen', () => {
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Página 1 de 2');
  });

  it('should emit page changes', () => {
    fixture.detectChanges();
    const pagerButtons = (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>(
      '.data-table-shell__pager button',
    );

    pagerButtons[1]?.click();

    expect(fixture.componentInstance.pageChanged).toBe(2);
  });

  it('should expose accessible pagination labels', () => {
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.querySelector('.data-table-shell__pager')?.getAttribute('aria-label')).toBe(
      'Paginação da listagem',
    );
    const pagerButtons = compiled.querySelectorAll('.data-table-shell__pager button');
    expect(pagerButtons[0]?.getAttribute('aria-label')).toBe('Página anterior');
    expect(pagerButtons[1]?.getAttribute('aria-label')).toBe('Próxima página');
  });
});

describe('SortableHeader', () => {
  let fixture: ComponentFixture<DataTableHost>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [DataTableHost] }).compileComponents();
    fixture = TestBed.createComponent(DataTableHost);
  });

  function header(): HTMLElement {
    return (fixture.nativeElement as HTMLElement).querySelector('th')!;
  }

  it('should put aria-sort on the header cell itself', () => {
    fixture.detectChanges();
    expect(header().getAttribute('aria-sort')).toBe('none');

    fixture.componentInstance.sortBy.set('name');
    fixture.detectChanges();
    expect(header().getAttribute('aria-sort')).toBe('ascending');

    fixture.componentInstance.sortDir.set('desc');
    fixture.detectChanges();
    expect(header().getAttribute('aria-sort')).toBe('descending');
  });

  it('should sort a new column ascending, not by flipping the current direction', () => {


    fixture.componentInstance.sortBy.set('createdAt');
    fixture.componentInstance.sortDir.set('desc');
    fixture.detectChanges();

    header().querySelector('button')!.click();

    expect(fixture.componentInstance.sortChanged).toEqual({ sortBy: 'name', sortDir: 'asc' });
  });

  it('should toggle direction on the column already sorted', () => {
    fixture.componentInstance.sortBy.set('name');
    fixture.componentInstance.sortDir.set('asc');
    fixture.detectChanges();

    header().querySelector('button')!.click();

    expect(fixture.componentInstance.sortChanged).toEqual({ sortBy: 'name', sortDir: 'desc' });
  });

  it('should be reachable and operable by keyboard', () => {
    fixture.detectChanges();
    const button = header().querySelector('button')!;

    expect(button.getAttribute('tabindex')).toBeNull();

    expect(button.textContent).toContain('Ordenar crescente');
  });

  it('should not rely on colour to show direction', () => {
    fixture.componentInstance.sortBy.set('name');
    fixture.detectChanges();

    expect(header().querySelector('.sortable-header__indicator')?.textContent?.trim()).toBe('↑');
  });
});
