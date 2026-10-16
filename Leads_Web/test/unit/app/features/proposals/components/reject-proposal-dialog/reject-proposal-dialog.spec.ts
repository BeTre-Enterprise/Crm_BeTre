import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RejectProposalDialog } from '@features/proposals/components/reject-proposal-dialog/reject-proposal-dialog';

describe('RejectProposalDialog', () => {
  let fixture: ComponentFixture<RejectProposalDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [RejectProposalDialog] }).compileComponents();
    fixture = TestBed.createComponent(RejectProposalDialog);
    fixture.componentRef.setInput('open', true);
    fixture.detectChanges();
  });

  it('should require reason before rejecting proposal', () => {
    const confirmed = vi.fn();
    fixture.componentInstance.confirmed.subscribe(confirmed);

    (fixture.componentInstance as unknown as { confirm(): void }).confirm();
    fixture.detectChanges();

    expect(confirmed).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Informe o motivo da rejeição.',
    );

    fixture.componentInstance['reason'].set('Cliente adiou o investimento');
    fixture.componentInstance['markOpportunityAsLost'].set(true);
    (fixture.componentInstance as unknown as { confirm(): void }).confirm();

    expect(confirmed).toHaveBeenCalledWith({
      reason: 'Cliente adiou o investimento',
      markOpportunityAsLost: true,
    });
  });
});
