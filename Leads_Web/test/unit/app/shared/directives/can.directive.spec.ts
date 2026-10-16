import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import type { AuthUserDto, Capability } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';

import { CanDirective } from '@shared/directives/can.directive';

@Component({
  imports: [CanDirective],
  template: `
    <button *appCan="'opportunities.close'; else readonly">Ganha</button>
    <ng-template #readonly><span>Somente leitura</span></ng-template>
    <span *appCan="['proposals.write', 'proposals.send']">Enviar proposta</span>
  `,
})
class Host {}

describe('CanDirective', () => {
  function setup(...capabilities: Capability[]) {
    const granted = new Set<Capability>(capabilities);

    const user = signal<AuthUserDto | null>({
      capabilities: Object.fromEntries([...granted].map((c) => [c, 'all'])),
    } as unknown as AuthUserDto);

    const auth = {
      user,
      can: (c: Capability) => granted.has(c),
      canAll: (list: readonly Capability[]) => list.every((c) => granted.has(c)),
    };

    TestBed.configureTestingModule({
      imports: [Host],
      providers: [{ provide: AuthService, useValue: auth }],
    });

    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();


    const resession = (...next: Capability[]) => {
      granted.clear();
      for (const capability of next) granted.add(capability);
      user.set({
        capabilities: Object.fromEntries(next.map((c) => [c, 'all'])),
      } as unknown as AuthUserDto);
      fixture.detectChanges();
    };

    return {
      fixture,
      resession,
      text: () => (fixture.nativeElement as HTMLElement).textContent ?? '',
    };
  }

  beforeEach(() => TestBed.resetTestingModule());

  it('renders the action when the session has the capability', () => {
    const { text } = setup('opportunities.close');

    expect(text()).toContain('Ganha');
    expect(text()).not.toContain('Somente leitura');
  });

  it('renders the readonly template instead of leaving a hole in the screen', () => {


    const { text } = setup();

    expect(text()).not.toContain('Ganha');
    expect(text()).toContain('Somente leitura');
  });

  it('hides a multi-capability action when only part of it is granted', () => {
    expect(setup('proposals.write').text()).not.toContain('Enviar proposta');
  });

  it('shows a multi-capability action once every capability is granted', () => {
    expect(setup('proposals.write', 'proposals.send').text()).toContain('Enviar proposta');
  });

  it('reflects a session that changed without the page reloading', () => {


    const { text, resession } = setup('opportunities.close');

    expect(text()).toContain('Ganha');

    resession();

    expect(text()).not.toContain('Ganha');
    expect(text()).toContain('Somente leitura');
  });
});
