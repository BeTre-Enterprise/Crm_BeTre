import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';

import { Listbox } from '@shared/ui/forms/listbox/listbox';
import type { SelectOption } from '@shared/ui/forms/select-option';

const OPTIONS: readonly SelectOption[] = [
  { value: '', label: 'Todos' },
  { value: 'call', label: 'Ligação' },
  { value: 'meeting', label: 'Reunião' },
  { value: 'legacy', label: 'Arquivado', disabled: true },
  { value: 'mail', label: 'E-mail' },
];

@Component({
  imports: [Listbox],
  template: `
    <app-listbox
      controlId="tipo"
      ariaLabel="Tipo"
      [options]="options()"
      [value]="value()"
      (valueChange)="value.set($event)"
      (touched)="touchedCount = touchedCount + 1"
    />
  `,
})
class HostComponent {
  readonly options = signal<readonly SelectOption[]>(OPTIONS);
  readonly value = signal<string | null>('call');
  touchedCount = 0;
}

describe('Listbox', () => {
  let fixture: ReturnType<typeof TestBed.createComponent<HostComponent>>;

  const trigger = () =>
    (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('#tipo')!;
  const menu = () => document.querySelector('#tipo-listbox');
  const optionEls = () => Array.from(document.querySelectorAll('#tipo-listbox [role="option"]'));
  const labels = () =>
    optionEls().map((option) => option.querySelector('.listbox__label')?.textContent?.trim());

  const key = (target: Element, init: KeyboardEventInit) => {
    target.dispatchEvent(new KeyboardEvent('keydown', { bubbles: true, ...init }));
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [HostComponent] }).compileComponents();
    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
  });

  it('mostra no gatilho o rótulo da opção escolhida, não o valor', () => {
    expect(trigger().textContent).toContain('Ligação');
    expect(trigger().getAttribute('aria-expanded')).toBe('false');
    expect(menu()).toBeNull();
  });

  it('abre no clique e anuncia a lista', () => {
    trigger().click();
    fixture.detectChanges();

    expect(trigger().getAttribute('aria-expanded')).toBe('true');
    expect(trigger().getAttribute('aria-controls')).toBe('tipo-listbox');
    expect(labels()).toEqual(['Todos', 'Ligação', 'Reunião', 'Arquivado', 'E-mail']);
  });

  it('marca a opção escolhida com aria-selected e com texto, não só com cor', () => {
    trigger().click();
    fixture.detectChanges();

    const selected = optionEls().filter(
      (option) => option.getAttribute('aria-selected') === 'true',
    );

    expect(selected).toHaveLength(1);
    expect(selected[0].textContent).toContain('Ligação');

    expect(selected[0].textContent).toContain('selecionado');
  });

  it('abre pelo teclado com a opção atual ativa, e não move o foco do gatilho', () => {
    trigger().focus();
    key(trigger(), { key: 'ArrowDown' });

    expect(trigger().getAttribute('aria-activedescendant')).toBe('tipo-opt-call');
    expect(document.activeElement).toBe(trigger());
  });

  it('navega com as setas e escolhe com Enter', () => {
    key(trigger(), { key: 'ArrowDown' });
    key(trigger(), { key: 'ArrowDown' });
    expect(trigger().getAttribute('aria-activedescendant')).toBe('tipo-opt-meeting');

    key(trigger(), { key: 'Enter' });
    expect(fixture.componentInstance.value()).toBe('meeting');
    expect(menu()).toBeNull();
  });

  it('pula a opção desativada em vez de parar nela', () => {
    key(trigger(), { key: 'ArrowDown' });
    key(trigger(), { key: 'ArrowDown' });
    key(trigger(), { key: 'ArrowDown' });

    expect(trigger().getAttribute('aria-activedescendant')).toBe('tipo-opt-mail');
  });

  it('não deixa escolher opção desativada no clique', () => {
    trigger().click();
    fixture.detectChanges();

    const disabled = optionEls().find(
      (option) => option.getAttribute('aria-disabled') === 'true',
    ) as HTMLElement;
    disabled.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.value()).toBe('call');
  });

  it('Escape fecha, devolve o foco ao gatilho e não altera o valor', () => {
    key(trigger(), { key: 'ArrowDown' });
    key(trigger(), { key: 'ArrowDown' });
    key(trigger(), { key: 'Escape' });

    expect(menu()).toBeNull();
    expect(document.activeElement).toBe(trigger());
    expect(fixture.componentInstance.value()).toBe('call');
  });

  it('avisa que o campo foi visitado quando o menu fecha', () => {
    trigger().click();
    fixture.detectChanges();
    key(trigger(), { key: 'Escape' });

    expect(fixture.componentInstance.touchedCount).toBe(1);
  });

  it('deixa voltar para a opção vazia, que em filtro é uma resposta e não ausência', () => {
    trigger().click();
    fixture.detectChanges();

    (optionEls()[0] as HTMLElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.value()).toBe('');
    expect(trigger().textContent).toContain('Todos');
  });

  it('escolhe direto ao digitar com o menu fechado, como o select nativo', () => {
    key(trigger(), { key: 'r' });

    expect(fixture.componentInstance.value()).toBe('meeting');
  });

  it('lista longa ganha busca, que filtra as opções', async () => {
    fixture.componentInstance.options.set([
      ...OPTIONS,
      ...Array.from({ length: 8 }, (_, index) => ({
        value: `owner-${index}`,
        label: `Responsável ${index}`,
      })),
    ]);
    fixture.detectChanges();

    trigger().click();
    fixture.detectChanges();

    const search = document.querySelector<HTMLInputElement>('#tipo-search');
    expect(search).not.toBeNull();

    search!.value = 'Responsável 3';
    search!.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();

    expect(labels()).toEqual(['Responsável 3']);
  });
});
