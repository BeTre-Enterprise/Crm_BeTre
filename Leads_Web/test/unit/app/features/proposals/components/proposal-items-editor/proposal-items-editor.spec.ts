import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormArray } from '@angular/forms';

import { ProposalItemsEditor, ProposalItemGroup } from '@features/proposals/components/proposal-items-editor/proposal-items-editor';

describe('ProposalItemsEditor', () => {
  let fixture: ComponentFixture<ProposalItemsEditor>;
  let items: FormArray<ProposalItemGroup>;

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';
  const ids = () =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('[id]')).map(
      (element) => element.id,
    );

  const internals = () =>
    fixture.componentInstance as unknown as {
      lineSubtotal(item: ProposalItemGroup): number | null;
      applyCatalog(index: number): void;
      move(index: number, to: 'up' | 'down' | 'top' | 'bottom'): void;
      addItem(): void;
      removeItem(index: number): void;
    };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ProposalItemsEditor] }).compileComponents();

    items = new FormArray<ProposalItemGroup>([ProposalItemsEditor.createItem()]);
    items.at(0).patchValue({ title: 'Implantação', quantity: 2, unitPrice: 100 });

    fixture = TestBed.createComponent(ProposalItemsEditor);
    fixture.componentRef.setInput('items', items);
    fixture.componentRef.setInput('catalog', [{ id: 'svc-1', name: 'Discovery' }]);
    fixture.detectChanges();
  });

  it('mostra o subtotal da linha em edição', () => {
    expect(text()).toContain('R$');
    expect(internals().lineSubtotal(items.at(0))).toBe(200);
  });

  it('completa o título a partir do catálogo quando ele está vazio', () => {
    items.at(0).patchValue({ title: '', serviceCatalogItemId: 'svc-1' });
    internals().applyCatalog(0);

    expect(items.at(0).controls.title.value).toBe('Discovery');
  });

  it('nasce como cobrança única, que é o que todo item era antes da #62', () => {
    expect(items.at(0).controls.nature.value).toBe('OneTime');
    expect(ids()).not.toContain('frequency-0');
    expect(ids()).not.toContain('consideration-0');
  });

  it('pergunta a recorrência apenas do item recorrente', () => {
    items.at(0).controls.nature.setValue('Recurring');
    fixture.detectChanges();

    expect(ids()).toContain('frequency-0');
    expect(ids()).toContain('interval-0');
    expect(text()).toContain('Valor por ciclo');
  });

  it('deixa o fim da recorrência ser declarado de uma forma só', () => {
    items.at(0).controls.nature.setValue('Recurring');
    fixture.detectChanges();


    expect(items.at(0).controls.recurrenceEnd.value).toBe('indefinite');
    expect(ids()).not.toContain('end-at-0');
    expect(ids()).not.toContain('cycles-0');

    items.at(0).controls.recurrenceEnd.setValue('date');
    fixture.detectChanges();
    expect(ids()).toContain('end-at-0');
    expect(ids()).not.toContain('cycles-0');

    items.at(0).controls.recurrenceEnd.setValue('cycles');
    fixture.detectChanges();
    expect(ids()).toContain('cycles-0');
    expect(ids()).not.toContain('end-at-0');
  });

  it('não pede quantidade nem preço do item sem cobrança', () => {
    items.at(0).controls.nature.setValue('NonFinancial');
    fixture.detectChanges();

    expect(ids()).not.toContain('quantity-0');
    expect(ids()).not.toContain('unit-0');
    expect(internals().lineSubtotal(items.at(0))).toBeNull();


    expect(ids()).toContain('consideration-0');
    expect(text()).toContain('O que a empresa recebe em troca');
  });

  it('reordena pelos botões, sem depender de arrastar', () => {
    internals().addItem();
    items.at(1).patchValue({ title: 'Segundo' });
    internals().addItem();
    items.at(2).patchValue({ title: 'Terceiro' });

    internals().move(2, 'top');

    expect(items.controls.map((item) => item.controls.title.value)).toEqual([
      'Terceiro',
      'Implantação',
      'Segundo',
    ]);

    internals().move(0, 'down');
    expect(items.controls.map((item) => item.controls.title.value)).toEqual([
      'Implantação',
      'Terceiro',
      'Segundo',
    ]);
  });

  it('não reordena nem remove quando a versão é leitura', () => {

    fixture.componentRef.setInput('readonly', true);
    fixture.detectChanges();
    internals().addItem();
    internals().addItem();

    expect(items.length).toBe(1);

    internals().move(0, 'down');
    expect(items.at(0).controls.title.value).toBe('Implantação');
  });

  it('mantém ao menos um item na composição', () => {
    internals().removeItem(0);
    expect(items.length).toBe(1);
  });
});
