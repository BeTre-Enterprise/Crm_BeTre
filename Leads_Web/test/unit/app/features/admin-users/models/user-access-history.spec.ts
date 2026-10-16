import type { AuditLogDto } from '@features/audit/models/audit-logs.models';

import { toAccessEvents } from '@features/admin-users/models/user-access-history';

function log(partial: Partial<AuditLogDto> & { action: string }): AuditLogDto {
  return {
    id: 'audit-1',
    occurredAt: '2026-05-02T10:00:00Z',
    entityType: 'User',
    entityId: 'user-1',
    requestId: 'req-1',
    traceId: 'trace-1',
    ...partial,
  };
}

describe('user access history', () => {
  it('reads a role change as a sentence, in both directions', () => {
    const [event] = toAccessEvents([
      log({
        action: 'UserUpdate',
        oldValuesJson: JSON.stringify({ Roles: ['Comercial'] }),
        newValuesJson: JSON.stringify({ Roles: ['Admin'] }),
      }),
    ]);

    expect(event.summary).toBe('Papéis alterados de Comercial para Admin.');

    expect(event.tone).toBe('danger');
  });

  it('marks losing Admin as a warning, not as a routine change', () => {
    const [event] = toAccessEvents([
      log({
        action: 'UserUpdate',
        oldValuesJson: JSON.stringify({ Roles: ['Admin'] }),
        newValuesJson: JSON.stringify({ Roles: ['Leitura'] }),
      }),
    ]);

    expect(event.tone).toBe('warning');
  });

  it('drops an update that did not change access', () => {


    const events = toAccessEvents([
      log({
        action: 'UserUpdate',
        oldValuesJson: JSON.stringify({ Name: 'Ana', Roles: ['Comercial'] }),
        newValuesJson: JSON.stringify({ Name: 'Ana Souza', Roles: ['Comercial'] }),
      }),
    ]);

    expect(events).toEqual([]);
  });

  it('describes the lifecycle events in plain language', () => {
    const events = toAccessEvents([
      log({
        id: 'a',
        action: 'UserCreate',
        newValuesJson: JSON.stringify({ Roles: ['Comercial'] }),
      }),
      log({ id: 'b', action: 'UserDeactivate' }),
      log({ id: 'c', action: 'UserActivate' }),
      log({ id: 'd', action: 'UserResetPassword' }),
    ]);

    expect(events.map((event) => event.summary)).toEqual([
      'Convite enviado com Comercial.',
      'Acesso desativado. Histórico e responsabilidades preservados.',
      'Acesso reativado.',
      'Acesso reemitido: link de uso único enviado e sessões abertas encerradas.',
    ]);
  });

  it('ignores audit entries that are not about access', () => {
    expect(toAccessEvents([log({ action: 'CompanyUpdate' })])).toEqual([]);
  });

  it('survives a payload that is not the JSON it expected', () => {


    const events = toAccessEvents([
      log({ action: 'UserUpdate', oldValuesJson: 'não é json', newValuesJson: '{{' }),
      log({ id: 'b', action: 'UserActivate' }),
    ]);

    expect(events.map((event) => event.summary)).toEqual(['Acesso reativado.']);
  });

  it('never carries the technical side of the audit into the event', () => {
    const [event] = toAccessEvents([
      log({ action: 'UserActivate', ip: '203.0.113.10', userAgent: 'curl/8', actorEmail: 'a@b.c' }),
    ]);

    expect(Object.keys(event).sort()).toEqual([
      'actorEmail',
      'id',
      'occurredAt',
      'summary',
      'tone',
    ]);
  });
});
