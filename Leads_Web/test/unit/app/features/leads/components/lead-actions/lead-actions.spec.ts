import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';

import type { LeadStatus } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

import { LeadActions } from '@features/leads/components/lead-actions/lead-actions';

describe('LeadActions', () => {
  async function setup(status: LeadStatus): Promise<ComponentFixture<LeadActions>> {
    await TestBed.configureTestingModule({
      imports: [LeadActions],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authStub({ capabilities: FULL_ACCESS }) },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(LeadActions);
    fixture.componentRef.setInput('leadId', 'lead-1');
    fixture.componentRef.setInput('status', status);
    fixture.detectChanges();
    return fixture;
  }

  function text(fixture: ComponentFixture<LeadActions>): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  it('oferece converter e descartar enquanto o lead está em triagem', async () => {
    const fixture = await setup('Created');

    expect(text(fixture)).toContain('Converter');
    expect(text(fixture)).toContain('Descartar');
    expect(text(fixture)).toContain('Editar');
  });



  it('não oferece converter, descartar nem editar num lead já convertido', async () => {
    const fixture = await setup('Processed');

    expect(text(fixture)).not.toContain('Converter');
    expect(text(fixture)).not.toContain('Descartar');
    expect(text(fixture)).not.toContain('Editar');
  });

  it('não oferece as ações de triagem num lead descartado', async () => {
    const fixture = await setup('Discarded');

    expect(text(fixture)).not.toContain('Converter');
    expect(text(fixture)).not.toContain('Descartar');
  });



  it('explica que o lead convertido chegou ao fim do ciclo', async () => {
    expect(text(await setup('Processed'))).toContain('Lead convertido');
  });

  it('explica que descarte não se reabre', async () => {
    expect(text(await setup('Discarded'))).toContain('crie um lead novo');
  });


  it('permite registrar atividade mesmo depois do fim do ciclo', async () => {
    const fixture = await setup('Processed');

    const link = [...fixture.nativeElement.querySelectorAll('a')].find((a: HTMLAnchorElement) =>
      a.textContent?.includes('Registrar atividade'),
    ) as HTMLAnchorElement;

    expect(link.getAttribute('href')).toContain('/app/activities/new');
    expect(link.getAttribute('href')).toContain('leadId=lead-1');
  });
});
