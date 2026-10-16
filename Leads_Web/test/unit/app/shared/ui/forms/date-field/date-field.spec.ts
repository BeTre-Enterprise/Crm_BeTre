import { Component, signal } from '@angular/core';
import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';

import { DateField } from '@shared/ui/forms/date-field/date-field';

@Component({
  imports: [DateField, ReactiveFormsModule],
  template: `<app-date-field label="Vencimento" controlId="v" [formControl]="control" />`,
})
class Host {
  readonly control = new FormControl<string | null>('2026-05-15');
  readonly min = signal<string | null>(null);
}

describe('DateField', () => {
  let fixture: ComponentFixture<Host>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [Host] }).compileComponents();
    fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
  });

  const el = (sel: string) => (fixture.nativeElement as HTMLElement).querySelector(sel);
  const abrir = () => {
    (el('.date-field__trigger') as HTMLButtonElement).click();
    fixture.detectChanges();
  };

  it('mantém o input nativo type=date — digitação e formato continuam do navegador', () => {
    expect((el('.date-field__input') as HTMLInputElement).type).toBe('date');
    expect((el('.date-field__input') as HTMLInputElement).value).toBe('2026-05-15');
  });

  it('o calendário só existe depois de aberto', () => {
    expect(el('[role="dialog"]')).toBeNull();
    abrir();
    expect(el('[role="dialog"]')).not.toBeNull();
  });

  it('abre no mês do valor atual, não no mês corrente', () => {
    abrir();
    expect(el('.date-calendar__month')?.textContent?.trim()).toBe('Maio de 2026');
  });



  it('mostra sempre seis semanas, mesmo em meses curtos', () => {
    abrir();
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('.date-calendar__week').length).toBe(6);
  });

  it('escolher um dia atualiza o formulário e fecha o calendário', () => {
    abrir();
    (el('#v-day-2026-05-20') as HTMLElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.control.value).toBe('2026-05-20');
    expect(el('[role="dialog"]')).toBeNull();
  });

  it('"Limpar" devolve o campo ao vazio', () => {
    abrir();
    const limpar = [...(fixture.nativeElement as HTMLElement).querySelectorAll('.date-calendar__action')]
      .find((b) => b.textContent?.includes('Limpar')) as HTMLButtonElement;
    limpar.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.control.value).toBeNull();
  });



  it('a grade é um único alvo de tabulação, com a célula ativa anunciada por ARIA', () => {
    abrir();
    const grid = el('[role="grid"]') as HTMLElement;

    expect(grid.getAttribute('tabindex')).toBe('0');
    expect(grid.getAttribute('aria-activedescendant')).toBe('v-day-2026-05-15');
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('[role="gridcell"][tabindex]').length).toBe(0);
  });

  it('a seta anda um dia e a seta para baixo, uma semana', () => {
    abrir();
    const grid = el('[role="grid"]') as HTMLElement;

    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(grid.getAttribute('aria-activedescendant')).toBe('v-day-2026-05-16');

    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown' }));
    fixture.detectChanges();
    expect(grid.getAttribute('aria-activedescendant')).toBe('v-day-2026-05-23');
  });

  it('PageDown troca de mês levando o cursor junto', () => {
    abrir();
    const grid = el('[role="grid"]') as HTMLElement;

    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'PageDown' }));
    fixture.detectChanges();

    expect(el('.date-calendar__month')?.textContent?.trim()).toBe('Junho de 2026');
    expect(grid.getAttribute('aria-activedescendant')).toBe('v-day-2026-06-15');
  });

  it('Enter escolhe o dia sob o cursor e Escape fecha sem escolher', () => {
    abrir();
    let grid = el('[role="grid"]') as HTMLElement;
    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    fixture.detectChanges();
    expect(fixture.componentInstance.control.value).toBe('2026-05-16');

    abrir();
    grid = el('[role="grid"]') as HTMLElement;
    grid.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(el('[role="dialog"]')).toBeNull();
    expect(fixture.componentInstance.control.value).toBe('2026-05-16');
  });
});
