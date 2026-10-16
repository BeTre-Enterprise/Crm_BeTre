import {
  auditActionTone,
  auditEntityLink,
  formatAuditJson,
  hasAuditJson,
  type AuditLogDto,
} from '@features/audit/models/audit-logs.models';

describe('audit logs models', () => {
  it('builds contextual entity links when supported', () => {
    expect(
      auditEntityLink({ action: 'CompanyUpdate', entityType: 'Company', entityId: 'company-1' }),
    ).toEqual({
      label: 'Abrir empresa',
      commands: ['/app/companies', 'company-1'],
    });

    expect(auditEntityLink({ action: 'Update', entityType: 'Unknown', entityId: 'x' })).toBeNull();
    expect(auditEntityLink({ action: 'Update', entityType: 'Company', entityId: null })).toBeNull();
    expect(
      auditEntityLink({
        action: 'OpportunityStageReorder',
        entityType: 'OpportunityStage',
        entityId: 'pipeline',
      }),
    ).toEqual({
      label: 'Abrir etapas',
      commands: ['/app/opportunity-stages'],
    });
  });

  it('classifies sensitive actions with useful tones', () => {
    expect(auditActionTone('UserDeactivated')).toBe('danger');
    expect(auditActionTone('OpportunityUpdated')).toBe('warning');
    expect(auditActionTone('ProposalAccepted')).toBe('success');
    expect(auditActionTone('Login')).toBe('info');
  });

  it('formats metadata json and detects available json blocks', () => {
    expect(formatAuditJson('{"name":"BeTre"}')).toContain('\n');
    expect(formatAuditJson('raw value')).toBe('raw value');

    const log = {
      id: 'audit-1',
      occurredAt: '2026-05-14T10:00:00Z',
      action: 'Update',
      entityType: 'Company',
      requestId: 'req',
      traceId: 'trace',
      metadataJson: '{"x":1}',
    } satisfies AuditLogDto;

    expect(hasAuditJson(log)).toBe(true);
  });
});
