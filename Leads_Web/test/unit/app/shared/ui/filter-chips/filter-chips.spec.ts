import { ComponentFixture, TestBed } from '@angular/core/testing';

import { FilterChips } from '@shared/ui/filter-chips/filter-chips';

describe('FilterChips', () => {
  let fixture: ComponentFixture<FilterChips>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [FilterChips] }).compileComponents();
    fixture = TestBed.createComponent(FilterChips);
    fixture.componentRef.setInput('chips', [
      { id: '', label: 'Todas' },
      { id: 'open', label: 'Abertas', count: 7 },
      { id: 'won', label: 'Ganhas' },
    ]);
    fixture.componentRef.setInput('ariaLabel', 'Filtro por status');
    fixture.componentRef.setInput('active', '');
    fixture.detectChanges();
  });

  const radios = (): HTMLButtonElement[] =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('[role="radio"]'));

  it('expoe o grupo e a opcao ativa por ARIA, nao so por cor', () => {
    const group = (fixture.nativeElement as HTMLElement).querySelector('[role="radiogroup"]');
    expect(group?.getAttribute('aria-label')).toBe('Filtro por status');
    expect(radios().map((chip) => chip.getAttribute('aria-checked'))).toEqual([
      'true',
      'false',
      'false',
    ]);
  });

  it('nao usa aria-current: filtro e selecao, nao localizacao de navegacao', () => {
    expect(radios().some((chip) => chip.hasAttribute('aria-current'))).toBe(false);
  });

  it('atravessar a faixa custa uma tabulada, nao uma por opcao', () => {
    expect(radios().map((chip) => chip.getAttribute('tabindex'))).toEqual(['0', '-1', '-1']);
  });

  it('a seta seleciona, como manda o padrao de radiogroup', () => {
    let escolhido = '';
    fixture.componentInstance.activeChange.subscribe((id: string) => (escolhido = id));

    radios()[0]?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));

    expect(escolhido).toBe('open');
  });

  it('a seta circula nas pontas em vez de parar', () => {
    let escolhido = '';
    fixture.componentInstance.activeChange.subscribe((id: string) => (escolhido = id));

    radios()[0]?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }));

    expect(escolhido).toBe('won');
  });

  it('mostra a contagem quando ela existe, e omite quando nao', () => {
    const counts = radios().map((chip) => chip.querySelector('.filter-chips__count')?.textContent?.trim());
    expect(counts).toEqual([undefined, '7', undefined]);
  });
});
