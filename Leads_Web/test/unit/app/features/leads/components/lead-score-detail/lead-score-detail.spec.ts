import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';

import { LeadsService } from '@features/leads/services/leads.service';
import { LeadScoreDetail } from '@features/leads/components/lead-score-detail/lead-score-detail';

const EXPLANATION = {
  leadId: 'lead-1',
  total: 78,
  maxTotal: 100,
  version: 1,
  calculatedAt: '2026-05-06T12:00:00Z',
  components: [
    { component: 'source', points: 20, maxPoints: 20, reason: 'Origem classificada como indicação.' },
    { component: 'intent', points: 0, maxPoints: 25, reason: 'A mensagem não descreve o que a pessoa quer.' },
  ],
};

describe('LeadScoreDetail', () => {
  async function setup(explain = vi.fn().mockReturnValue(of(EXPLANATION))): Promise<{
    fixture: ComponentFixture<LeadScoreDetail>;
    explain: ReturnType<typeof vi.fn>;
  }> {
    await TestBed.configureTestingModule({
      imports: [LeadScoreDetail],
      providers: [{ provide: LeadsService, useValue: { explainScore: explain } }],
    }).compileComponents();

    const fixture = TestBed.createComponent(LeadScoreDetail);
    fixture.componentRef.setInput('leadId', 'lead-1');
    fixture.componentRef.setInput('score', 78);
    fixture.detectChanges();
    return { fixture, explain };
  }



  it('só busca a composição quando alguém pergunta', async () => {
    const { fixture, explain } = await setup();

    expect(explain).not.toHaveBeenCalled();

    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();

    expect(explain).toHaveBeenCalledWith('lead-1');
  });



  it('mostra cada dimensão com o teto dela', async () => {
    const { fixture } = await setup();

    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Origem');
    expect(text).toContain('20 / 20');
    expect(text).toContain('Intenção');
    expect(text).toContain('0 / 25');
    expect(text).toContain('Total 78 de 100');
  });

  it('não busca duas vezes ao reabrir', async () => {
    const { fixture, explain } = await setup();
    const trigger = fixture.nativeElement.querySelector('button');

    trigger.click();
    fixture.detectChanges();
    trigger.click();
    fixture.detectChanges();
    trigger.click();
    fixture.detectChanges();

    expect(explain).toHaveBeenCalledTimes(1);
  });


  it('diz que falhou em vez de mostrar um painel vazio', async () => {
    const { fixture } = await setup(vi.fn().mockReturnValue(throwError(() => new Error('offline'))));

    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain(
      'Não foi possível carregar a composição',
    );
  });
});
