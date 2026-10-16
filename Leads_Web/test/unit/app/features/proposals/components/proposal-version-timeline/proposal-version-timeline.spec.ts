import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { ProposalVersionTimeline } from '@features/proposals/components/proposal-version-timeline/proposal-version-timeline';
import type { ProposalVersionSummaryDto } from '@features/proposals/models/proposals.models';

describe('ProposalVersionTimeline', () => {
  let fixture: ComponentFixture<ProposalVersionTimeline>;

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  const render = (versions: readonly ProposalVersionSummaryDto[], currentId = '') => {
    fixture = TestBed.createComponent(ProposalVersionTimeline);
    fixture.componentRef.setInput('versions', versions);
    fixture.componentRef.setInput('currentId', currentId);
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProposalVersionTimeline],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('conta a negociação em ordem, e não por nome de arquivo', () => {
    render([
      {
        id: 'v2',
        version: 2,
        status: 'Accepted',
        effectiveStatus: 'Accepted',
        finalPrice: 2000,
        currency: 'BRL',
        acceptedAt: '2026-03-10T10:00:00Z',
        derivedFromProposalId: 'v1',
      },
      {
        id: 'v1',
        version: 1,
        status: 'Rejected',
        effectiveStatus: 'Rejected',
        finalPrice: 1000,
        currency: 'BRL',
        rejectedAt: '2026-02-01T10:00:00Z',
        rejectedReason: 'Preço acima do orçamento',
      },
    ]);

    const rendered = text();
    expect(rendered.indexOf('v1')).toBeLessThan(rendered.indexOf('v2'));
    expect(rendered).toContain('Recusada pelo cliente');
    expect(rendered).toContain('Preço acima do orçamento');
    expect(rendered).toContain('Aceita pelo cliente');


    expect(rendered).toContain('Aberta a partir da v1');
  });

  it('mostra o status que vale hoje, e não o gravado', () => {


    render([
      {
        id: 'v1',
        version: 1,
        status: 'Sent',
        effectiveStatus: 'Expired',
        finalPrice: 1000,
        currency: 'BRL',
        validUntil: '2026-01-05T00:00:00Z',
      },
    ]);

    expect(text()).toContain('Validade vencida sem resposta');
    expect(text()).not.toContain('aguardando resposta');
  });

  it('distingue retirada pela empresa de recusa do cliente', () => {
    render([
      {
        id: 'v1',
        version: 1,
        status: 'Cancelled',
        effectiveStatus: 'Cancelled',
        finalPrice: 500,
        currency: 'BRL',
        cancelledAt: '2026-02-02T10:00:00Z',
        cancelReason: 'Cliente adiou o projeto',
      },
    ]);

    expect(text()).toContain('Retirada pela empresa');
    expect(text()).toContain('Cliente adiou o projeto');
    expect(text()).not.toContain('Recusada');
  });

  it('marca qual versão está aberta na tela', () => {
    render(
      [
        { id: 'v1', version: 1, status: 'Sent', finalPrice: 100, currency: 'BRL' },
        { id: 'v2', version: 2, status: 'Draft', finalPrice: 200, currency: 'BRL' },
      ],
      'v2',
    );

    expect(text()).toContain('nesta tela');

    expect((fixture.nativeElement as HTMLElement).querySelectorAll('a').length).toBe(1);
  });

  it('não inventa histórico quando existe uma versão só', () => {
    render([{ id: 'v1', version: 1, status: 'Draft', finalPrice: 0, currency: 'BRL' }], 'v1');

    expect(text()).toContain('Em rascunho');
    expect(text()).not.toContain('Aberta a partir da');
  });
});
