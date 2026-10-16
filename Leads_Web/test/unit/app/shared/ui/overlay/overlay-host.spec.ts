import { Component, signal } from '@angular/core';
import { TestBed, type ComponentFixture } from '@angular/core/testing';

import { OverlayHost } from '@shared/ui/overlay/overlay-host';

@Component({
  imports: [OverlayHost],
  template: `
    <button type="button" id="opener" (click)="open.set(true)">Abrir</button>

    @if (open()) {
      <div class="overlay" appOverlayHost (dismissed)="dismissed = dismissed + 1">
        <button type="button" class="backdrop" tabindex="-1">Fundo</button>
        <input id="first" />
        <button type="button" id="last" #last>Confirmar</button>
      </div>
    }
  `,
})
class OverlayHostFixture {
  readonly open = signal(false);
  dismissed = 0;
}

@Component({
  imports: [OverlayHost],
  template: `
    <button type="button" id="menu" (click)="open.set(true)">Menu</button>

    <nav appOverlayHost [appOverlayHostActive]="open()" (dismissed)="open.set(false)">
      <a href="#inicio" id="nav-first">Início</a>
    </nav>
  `,
})
class PersistentDrawerFixture {
  readonly open = signal(false);
}

@Component({
  imports: [OverlayHost],
  template: `
    @if (open()) {
      <div appOverlayHost [appOverlayHostInitialFocus]="cancel">
        <input id="reason" />
        <button type="button" #cancel id="cancel">Cancelar</button>
      </div>
    }
  `,
})
class PreferredFocusFixture {
  readonly open = signal(true);
}

function afterFocus(): Promise<void> {
  return new Promise((resolve) => queueMicrotask(() => resolve()));
}

describe('OverlayHost', () => {
  let fixture: ComponentFixture<OverlayHostFixture>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [OverlayHostFixture] }).compileComponents();
    fixture = TestBed.createComponent(OverlayHostFixture);

    document.body.appendChild(fixture.nativeElement as HTMLElement);
    fixture.detectChanges();
  });

  afterEach(() => (fixture.nativeElement as HTMLElement).remove());

  function el<T extends HTMLElement>(selector: string): T {
    return (fixture.nativeElement as HTMLElement).querySelector<T>(selector)!;
  }

  async function open(): Promise<void> {
    el<HTMLButtonElement>('#opener').focus();
    fixture.componentInstance.open.set(true);
    fixture.detectChanges();
    await afterFocus();
  }

  it('should move focus into the overlay when it opens', async () => {
    await open();


    expect(document.activeElement).toBe(el('#first'));
  });

  it('should skip elements that Tab cannot reach', async () => {
    await open();


    expect(document.activeElement).not.toBe(el('.backdrop'));
  });

  it('should keep Tab inside the overlay', async () => {
    await open();
    el<HTMLButtonElement>('#last').focus();

    const event = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
    el('.overlay').dispatchEvent(event);

    expect(event.defaultPrevented).toBe(true);
    expect(document.activeElement).toBe(el('#first'));
  });

  it('should wrap backwards from the first element', async () => {
    await open();
    el<HTMLInputElement>('#first').focus();

    const event = new KeyboardEvent('keydown', {
      key: 'Tab',
      shiftKey: true,
      bubbles: true,
      cancelable: true,
    });
    el('.overlay').dispatchEvent(event);

    expect(event.defaultPrevented).toBe(true);
    expect(document.activeElement).toBe(el('#last'));
  });

  it('should ask to be dismissed on Escape', async () => {
    await open();

    el('.overlay').dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));



    expect(fixture.componentInstance.dismissed).toBe(1);
    expect(fixture.componentInstance.open()).toBe(true);
  });

  it('should give focus back to whoever opened it', async () => {
    await open();
    expect(document.activeElement).not.toBe(el('#opener'));

    fixture.componentInstance.open.set(false);
    fixture.detectChanges();


    expect(document.activeElement).toBe(el('#opener'));
  });
});

describe('OverlayHost initial focus', () => {
  it('should honour the requested entry point', async () => {
    await TestBed.configureTestingModule({ imports: [PreferredFocusFixture] }).compileComponents();
    const fixture = TestBed.createComponent(PreferredFocusFixture);
    document.body.appendChild(fixture.nativeElement as HTMLElement);
    fixture.detectChanges();
    await afterFocus();



    expect(document.activeElement).toBe(
      (fixture.nativeElement as HTMLElement).querySelector('#cancel'),
    );

    (fixture.nativeElement as HTMLElement).remove();
  });
});

describe('OverlayHost on a persistent overlay', () => {
  let fixture: ComponentFixture<PersistentDrawerFixture>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PersistentDrawerFixture],
    }).compileComponents();
    fixture = TestBed.createComponent(PersistentDrawerFixture);
    document.body.appendChild(fixture.nativeElement as HTMLElement);
    fixture.detectChanges();
    await afterFocus();
  });

  afterEach(() => (fixture.nativeElement as HTMLElement).remove());

  function el<T extends HTMLElement>(selector: string): T {
    return (fixture.nativeElement as HTMLElement).querySelector<T>(selector)!;
  }

  it('should leave focus alone while closed', () => {


    expect(document.activeElement).not.toBe(el('#nav-first'));
  });

  it('should not trap Tab while closed', () => {
    el<HTMLAnchorElement>('#nav-first').focus();

    const event = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
    el('nav').dispatchEvent(event);

    expect(event.defaultPrevented).toBe(false);
  });

  it('should take and give back focus as it opens and closes', async () => {
    el<HTMLButtonElement>('#menu').focus();
    fixture.componentInstance.open.set(true);
    fixture.detectChanges();
    await afterFocus();

    expect(document.activeElement).toBe(el('#nav-first'));

    fixture.componentInstance.open.set(false);
    fixture.detectChanges();

    expect(document.activeElement).toBe(el('#menu'));
  });
});
