import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MarkLostDialog } from '@features/opportunities/components/mark-lost-dialog/mark-lost-dialog';

describe('MarkLostDialog', () => {
  let fixture: ComponentFixture<MarkLostDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [MarkLostDialog] }).compileComponents();
    fixture = TestBed.createComponent(MarkLostDialog);
    fixture.componentRef.setInput('open', true);
    fixture.componentRef.setInput('reasons', [
      { id: 'reason-budget', name: 'Sem orçamento', isActive: true },
      { id: 'reason-price', name: 'Preço', isActive: true },
    ]);
    fixture.detectChanges();
  });

  it('should require a classified reason before confirming loss', () => {
    const confirmed = vi.fn();
    fixture.componentInstance.confirmed.subscribe(confirmed);

    (fixture.componentInstance as unknown as { confirm(): void }).confirm();
    fixture.detectChanges();

    expect(confirmed).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Escolha o motivo da perda.',
    );

    fixture.componentInstance['lossReasonId'].set('reason-budget');
    (fixture.componentInstance as unknown as { confirm(): void }).confirm();

    expect(confirmed).toHaveBeenCalledWith({ lossReasonId: 'reason-budget', reason: '' });
  });

  it('sends the free text as detail, never as the reason itself', () => {


    const confirmed = vi.fn();
    fixture.componentInstance.confirmed.subscribe(confirmed);

    fixture.componentInstance['reason'].set('  Cliente adiou o projeto para o ano que vem  ');
    (fixture.componentInstance as unknown as { confirm(): void }).confirm();
    expect(confirmed).not.toHaveBeenCalled();

    fixture.componentInstance['lossReasonId'].set('reason-price');
    (fixture.componentInstance as unknown as { confirm(): void }).confirm();

    expect(confirmed).toHaveBeenCalledWith({
      lossReasonId: 'reason-price',
      reason: 'Cliente adiou o projeto para o ano que vem',
    });
  });

  it('only offers the reasons it was given', () => {
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLButtonElement>('#lost-reason-id')!.click();
    fixture.detectChanges();

    const options = Array.from(
      document.querySelectorAll('#lost-reason-id-listbox [role="option"]'),
    ).map((option) => option.querySelector('.listbox__label')?.textContent?.trim());

    expect(options).toEqual(['Selecione', 'Sem orçamento', 'Preço']);
  });
});
