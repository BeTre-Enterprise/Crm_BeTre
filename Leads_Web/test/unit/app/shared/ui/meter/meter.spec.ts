import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Meter } from '@shared/ui/meter/meter';

describe('Meter', () => {
  let fixture: ComponentFixture<Meter>;

  const set = (percent: number): void => {
    fixture.componentRef.setInput('percent', percent);
    fixture.componentRef.setInput('label', 'Probabilidade de fechamento');
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [Meter] }).compileComponents();
    fixture = TestBed.createComponent(Meter);
  });

  const fill = (): HTMLElement =>
    (fixture.nativeElement as HTMLElement).querySelector('.meter__fill')!;

  it('prende o valor na faixa em vez de deixar a barra vazar', () => {
    set(140);
    expect(fill().style.width).toBe('100%');

    set(-20);
    expect(fill().style.width).toBe('0%');
  });

  it('sobrevive a um valor que não é número', () => {
    set(Number.NaN);
    expect(fill().style.width).toBe('0%');
  });



  it('a trilha é decorativa e o número carrega o significado', () => {
    set(85);
    const host = fixture.nativeElement as HTMLElement;

    expect(host.querySelector('.meter__track')?.getAttribute('aria-hidden')).toBe('true');
    expect(host.querySelector('[role="progressbar"]')).toBeNull();
    expect(host.querySelector('.meter__value')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Probabilidade de fechamento 85%',
    );
  });
});
