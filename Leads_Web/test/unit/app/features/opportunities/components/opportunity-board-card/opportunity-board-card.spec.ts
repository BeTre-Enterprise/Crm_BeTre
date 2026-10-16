import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { OpportunityBoardCard } from '@features/opportunities/components/opportunity-board-card/opportunity-board-card';

describe('OpportunityBoardCard', () => {
  let fixture: ComponentFixture<OpportunityBoardCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OpportunityBoardCard],
      providers: [provideRouter([])],
    }).compileComponents();
    fixture = TestBed.createComponent(OpportunityBoardCard);
    fixture.componentRef.setInput('item', {
      id: 'opp-1',
      title: 'Projeto BI',
      companyName: 'Cliente SA',
      expectedValue: 12000,
      probability: 0.6,
      expectedCloseDate: '2026-05-20T00:00:00Z',
      ownerName: 'Maria Comercial',
    });
  });

  it('should render card data and emit explicit move action', () => {
    const move = vi.fn();
    fixture.componentRef.setInput('canMove', true);
    fixture.componentInstance.moveRequested.subscribe(move);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Projeto BI');
    expect(element.textContent).toContain('Cliente SA');
    expect(element.textContent).toContain('60%');

    element.querySelector('button')?.dispatchEvent(new Event('click'));
    expect(move).toHaveBeenCalledWith(expect.objectContaining({ id: 'opp-1' }));
  });

  it('should hide move action when user cannot move', () => {
    fixture.componentRef.setInput('canMove', false);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('button')).toBeNull();
  });
});
