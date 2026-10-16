import { describe, expect, it } from 'vitest';

import type { EntityTimelineItem } from '@shared/entity-context/models/entity-context.model';
import { groupTimelineByPeriod, timelineEventKind, timelineEventLabel } from '@shared/entity-context/models/timeline-catalog';

function item(eventType: string, occurredAt: string): EntityTimelineItem {
  return {
    id: `${eventType}-${occurredAt}`,
    occurredAt,
    eventType,
    title: eventType,
    entityType: 'Company',
    entityId: 'company-1',
    isSensitive: false,
  } as EntityTimelineItem;
}

describe('timeline catalog', () => {


  it('separa fato do sistema, interação e documento', () => {
    expect(timelineEventKind('OpportunityWon')).toBe('fact');
    expect(timelineEventKind('LeadConverted')).toBe('fact');
    expect(timelineEventKind('Meeting')).toBe('interaction');
    expect(timelineEventKind('ActivityCompleted')).toBe('interaction');
    expect(timelineEventKind('Attachment')).toBe('document');
    expect(timelineEventKind('ProposalSent')).toBe('document');
  });


  it('traduz o catálogo e não deixa o tipo cru na tela', () => {
    expect(timelineEventLabel('OpportunityStageChanged')).toBe('Mudança de etapa');
    expect(timelineEventLabel('AlgoQueAindaNaoExiste')).toBe('Algo Que Ainda Nao Existe');
    expect(timelineEventLabel(null)).toBe('Evento');
  });



  it('agrupa por proximidade, na ordem em que os eventos chegam', () => {
    const now = new Date('2026-06-15T12:00:00Z');
    const groups = groupTimelineByPeriod(
      [
        item('Meeting', '2026-06-15T09:00:00Z'),
        item('Note', '2026-06-15T08:00:00Z'),
        item('Attachment', '2026-06-14T10:00:00Z'),
        item('OpportunityCreated', '2026-06-11T10:00:00Z'),
        item('CompanyCreated', '2026-03-02T10:00:00Z'),
      ],
      now,
    );

    expect(groups.map((group) => group.label)).toEqual([
      'Hoje',
      'Ontem',
      'Esta semana',
      'março de 2026',
    ]);
    expect(groups[0].items).toHaveLength(2);
  });


  it('não descarta evento sem data', () => {
    const groups = groupTimelineByPeriod([item('Note', '')], new Date('2026-06-15T12:00:00Z'));

    expect(groups[0].label).toBe('Sem data');
  });
});
