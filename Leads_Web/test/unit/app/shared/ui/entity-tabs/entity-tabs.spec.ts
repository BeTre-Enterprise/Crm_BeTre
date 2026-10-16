import { ComponentFixture, TestBed } from '@angular/core/testing';

import { EntityTabs } from '@shared/ui/entity-tabs/entity-tabs';

describe('EntityTabs', () => {
  let fixture: ComponentFixture<EntityTabs>;
  let selected: string[];

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [EntityTabs] }).compileComponents();

    fixture = TestBed.createComponent(EntityTabs);
    fixture.componentRef.setInput('tabs', [
      { id: 'summary', label: 'Visão geral' },
      { id: 'activities', label: 'Atividades' },
      { id: 'history', label: 'Histórico' },
    ]);
    fixture.componentRef.setInput('active', 'summary');
    fixture.componentRef.setInput('ariaLabel', 'Seções do contato');

    selected = [];
    fixture.componentInstance.activeChange.subscribe((tab) => selected.push(tab));
    fixture.detectChanges();
  });

  function tabs(): HTMLButtonElement[] {
    return Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('[role="tab"]'),
    );
  }

  it('should expose the active tab to assistive technology', () => {
    const nav = (fixture.nativeElement as HTMLElement).querySelector('[role="tablist"]');

    expect(nav?.getAttribute('aria-label')).toBe('Seções do contato');
    expect(tabs().map((tab) => tab.getAttribute('aria-selected'))).toEqual([
      'true',
      'false',
      'false',
    ]);
  });

  it('should keep only the active tab in the tab order', () => {
    expect(tabs().map((tab) => tab.getAttribute('tabindex'))).toEqual(['0', '-1', '-1']);
  });

  it('should move between tabs with the arrow keys and wrap around', () => {
    tabs()[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    tabs()[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }));

    expect(selected).toEqual(['activities', 'history']);
  });

  it('should jump to the ends with Home and End', () => {
    tabs()[1].dispatchEvent(new KeyboardEvent('keydown', { key: 'End' }));
    tabs()[1].dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' }));

    expect(selected).toEqual(['history', 'summary']);
  });

  it('should ignore keys that are not navigation', () => {
    tabs()[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'a' }));

    expect(selected).toEqual([]);
  });
});
