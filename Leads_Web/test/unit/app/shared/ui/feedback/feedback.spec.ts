import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { ConfirmDialog } from '@shared/ui/dialogs/confirm-dialog';
import { StatusPill } from '@shared/ui/status-pill/status-pill';

import { InlineMessage } from '@shared/ui/feedback/inline-message/inline-message';
import { Skeleton } from '@shared/ui/feedback/skeleton/skeleton';
import { SEVERITY_GLYPH, SEVERITY_LABEL, severityLiveRole, type Severity } from '@shared/ui/feedback/severity';

const SEVERITIES: readonly Severity[] = ['neutral', 'info', 'success', 'warning', 'danger'];

describe('severity vocabulary', () => {
  it('should give every severity a glyph and a spoken label', () => {
    for (const severity of SEVERITIES) {
      expect(SEVERITY_GLYPH[severity], `glifo de ${severity}`).toBeTruthy();
      expect(SEVERITY_LABEL[severity], `rótulo de ${severity}`).toBeTruthy();
    }
  });

  it('should interrupt the reader only for attention and error', () => {

    expect(severityLiveRole('danger')).toBe('alert');
    expect(severityLiveRole('warning')).toBe('alert');
    expect(severityLiveRole('success')).toBe('status');
    expect(severityLiveRole('info')).toBe('status');
    expect(severityLiveRole('neutral')).toBe('status');
  });
});

describe('InlineMessage', () => {
  beforeEach(() => TestBed.configureTestingModule({ imports: [InlineMessage] }));

  function render(severity: Severity) {
    const fixture = TestBed.createComponent(InlineMessage);
    fixture.componentRef.setInput('severity', severity);
    fixture.componentRef.setInput('title', 'Proposta expirada');
    fixture.componentRef.setInput('message', 'Gere uma nova versão para reenviar.');
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('should never rely on colour alone', () => {
    for (const severity of SEVERITIES) {
      const element = render(severity);


      expect(element.querySelector('.inline-message__glyph')?.textContent?.trim()).toBe(
        SEVERITY_GLYPH[severity],
      );
      expect(element.querySelector('.inline-message__severity')?.textContent).toContain(
        SEVERITY_LABEL[severity],
      );
    }
  });

  it('should announce each severity with the right urgency', () => {
    expect(render('danger').querySelector('.inline-message')?.getAttribute('role')).toBe('alert');
    expect(render('success').querySelector('.inline-message')?.getAttribute('role')).toBe('status');
  });

  it('should render title and message', () => {
    const element = render('warning');

    expect(element.textContent).toContain('Proposta expirada');
    expect(element.textContent).toContain('Gere uma nova versão para reenviar.');
  });
});

describe('StatusPill', () => {
  beforeEach(() => TestBed.configureTestingModule({ imports: [StatusPill] }));

  function render(tone: string) {
    const fixture = TestBed.createComponent(StatusPill);
    fixture.componentRef.setInput('label', 'Aceita');
    fixture.componentRef.setInput('tone', tone);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('should show the severity glyph next to the label', () => {
    const element = render('success');

    expect(element.querySelector('.status-pill__glyph')?.textContent?.trim()).toBe(
      SEVERITY_GLYPH.success,
    );
    expect(element.textContent).toContain('Aceita');
  });

  it('should not invent a severity for presentation-only tones', () => {

    expect(render('muted').querySelector('.status-pill__glyph')).toBeNull();
    expect(render('brand').querySelector('.status-pill__glyph')).toBeNull();
  });
});

describe('Skeleton', () => {
  it('should stay out of the accessibility tree', () => {
    TestBed.configureTestingModule({ imports: [Skeleton] });
    const fixture = TestBed.createComponent(Skeleton);
    fixture.detectChanges();

    const element = (fixture.nativeElement as HTMLElement).querySelector('.skeleton');
    expect(element?.getAttribute('aria-hidden')).toBe('true');
  });
});

@Component({
  imports: [ConfirmDialog],
  template: `
    <app-confirm-dialog
      [open]="true"
      title="Excluir oportunidade"
      message="Esta ação não pode ser desfeita."
      confirmText="Excluir"
      tone="danger"
      [impact]="['Propostas vinculadas deixam de aparecer no pipeline.']"
      [requireReason]="requireReason"
      reasonLabel="Motivo da exclusão"
      (confirmed)="confirmedWith = $event"
      (cancelled)="cancelled = true"
    />
  `,
})
class DestructiveConfirmHost {
  requireReason = true;
  confirmedWith: string | null = null;
  cancelled = false;
}

describe('destructive confirmation', () => {
  beforeEach(() => TestBed.configureTestingModule({ imports: [DestructiveConfirmHost] }));

  function setup() {
    const fixture = TestBed.createComponent(DestructiveConfirmHost);
    fixture.detectChanges();

    return { fixture, element: fixture.nativeElement as HTMLElement, host: fixture.componentInstance };
  }

  it('should explain the impact instead of only asking for certainty', () => {
    const { element } = setup();

    expect(element.querySelector('.confirm-dialog__impact')?.textContent).toContain(
      'Propostas vinculadas deixam de aparecer no pipeline.',
    );
  });

  it('should refuse to confirm without the required reason', () => {
    const { fixture, element, host } = setup();

    element.querySelectorAll('button')[2].click();
    fixture.detectChanges();

    expect(host.confirmedWith).toBeNull();
    expect(element.querySelector('#confirm-dialog-reason-error')?.getAttribute('role')).toBe(
      'alert',
    );
  });

  it('should hand the reason to whoever confirmed', () => {
    const { fixture, element, host } = setup();

    const reason = element.querySelector<HTMLTextAreaElement>('#confirm-dialog-reason')!;
    reason.value = 'Duplicada do registro 42';
    reason.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    element.querySelectorAll('button')[2].click();
    fixture.detectChanges();

    expect(host.confirmedWith).toBe('Duplicada do registro 42');
  });

  it('should close on Escape, as any keyboard user expects', () => {
    const { fixture, element, host } = setup();

    element
      .querySelector('.confirm-dialog')!
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();

    expect(host.cancelled).toBe(true);
  });
});
