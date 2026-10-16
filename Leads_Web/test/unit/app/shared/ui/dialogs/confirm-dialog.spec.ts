import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';

describe('ConfirmDialog', () => {
  let fixture: ComponentFixture<ConfirmDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ConfirmDialog],
    }).compileComponents();

    fixture = TestBed.createComponent(ConfirmDialog);
    fixture.componentRef.setInput('open', true);
    fixture.detectChanges();
  });

  it('should emit confirmation', () => {
    const confirmed = vi.fn();
    fixture.componentInstance.confirmed.subscribe(confirmed);

    const button = (fixture.nativeElement as HTMLElement).querySelectorAll('button')[2];
    button.click();

    expect(confirmed).toHaveBeenCalledOnce();
  });

  it('should emit cancellation', () => {
    const cancelled = vi.fn();
    fixture.componentInstance.cancelled.subscribe(cancelled);

    const button = (fixture.nativeElement as HTMLElement).querySelector('button');
    button?.click();

    expect(cancelled).toHaveBeenCalledOnce();
  });
});
