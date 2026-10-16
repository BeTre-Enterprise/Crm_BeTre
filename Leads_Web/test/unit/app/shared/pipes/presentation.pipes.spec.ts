import { vi } from 'vitest';

import { DateTimePipe } from '@shared/pipes/date-time.pipe';
import { DateValuePipe } from '@shared/pipes/date-value.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { RelativeDatePipe } from '@shared/pipes/relative-date.pipe';
import { StatusLabelPipe } from '@shared/pipes/status-label.pipe';

describe('presentation pipes', () => {
  it('should format money in BRL by default', () => {
    expect(new MoneyPipe().transform(1250)).toContain('R$');
  });

  it('should format date and time values', () => {
    expect(new DateTimePipe().transform('2026-05-06T12:30:00Z')).toContain('06/05/2026');
  });

  it('should format date values', () => {
    expect(new DateValuePipe().transform('2026-05-06T12:30:00Z')).toBe('06/05/2026');
  });

  it('should map known statuses', () => {
    expect(new StatusLabelPipe().transform('accepted')).toBe('Aceito');
  });
});

describe('RelativeDatePipe', () => {
  const at = (iso: string) => new Date(iso);

  function withNow<T>(iso: string, run: () => T): T {
    vi.useFakeTimers();
    vi.setSystemTime(new Date(iso));
    try {
      return run();
    } finally {
      vi.useRealTimers();
    }
  }

  it('marca o proprio dia com a hora', () => {

    const label = withNow('2026-05-06T20:00:00Z', () =>
      new RelativeDatePipe().transform(at('2026-05-06T17:30:00Z')),
    );
    expect(label).toBe('Hoje 14:30');
  });

  it('trata a virada do dia civil, nao um bloco de 24h', () => {

    const label = withNow('2026-05-06T04:00:00Z', () =>
      new RelativeDatePipe().transform(at('2026-05-06T02:00:00Z')),
    );
    expect(label).toBe('Ontem');
  });

  it('conta dias enquanto a forma relativa ainda situa', () => {
    const label = withNow('2026-05-06T20:00:00Z', () =>
      new RelativeDatePipe().transform(at('2026-05-03T17:00:00Z')),
    );
    expect(label).toBe('3 dias');
  });

  it('volta para a data curta quando "N dias" deixa de ajudar', () => {
    const label = withNow('2026-05-06T20:00:00Z', () =>
      new RelativeDatePipe().transform(at('2026-03-28T17:00:00Z')),
    );
    expect(label).toBe('28/03/26');
  });

  it('devolve um traco para valor ausente ou invalido', () => {
    expect(new RelativeDatePipe().transform(null)).toBe('-');
    expect(new RelativeDatePipe().transform('nao e data')).toBe('-');
  });
});
