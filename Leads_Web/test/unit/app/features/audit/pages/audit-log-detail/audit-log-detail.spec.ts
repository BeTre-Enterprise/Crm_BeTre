import { Location } from '@angular/common';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { AuditLogsService } from '@features/audit/services/audit-logs.service';
import { AuditLogDetailPage } from '@features/audit/pages/audit-log-detail/audit-log-detail';

describe('AuditLogDetailPage', () => {
  let service: { getById: ReturnType<typeof vi.fn> };

  async function setup(
    stateAuditLog: unknown = null,
  ): Promise<ComponentFixture<AuditLogDetailPage>> {
    TestBed.resetTestingModule();
    const auditLog = {
      id: 'audit-1',
      occurredAt: '2026-05-14T10:00:00Z',
      actorEmail: 'admin@betre.local',
      action: 'CompanyUpdated',
      entityType: 'Company',
      entityId: 'company-1',
      requestId: 'req-1',
      traceId: 'trace-1',
      metadataJson: '{"field":"name"}',
    };
    service = {
      getById: vi.fn().mockReturnValue(of(auditLog)),
    };

    await TestBed.configureTestingModule({
      imports: [AuditLogDetailPage],
      providers: [
        provideRouter([]),
        { provide: AuditLogsService, useValue: service },
        { provide: Location, useValue: { getState: () => stateAuditLog ?? {} } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'audit-1' }) } },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(AuditLogDetailPage);
    fixture.detectChanges();
    return fixture;
  }

  it('renders detail from navigation state', async () => {
    const fixture = await setup({
      auditLog: {
        id: 'audit-1',
        occurredAt: '2026-05-14T10:00:00Z',
        actorEmail: 'admin@betre.local',
        action: 'CompanyUpdated',
        entityType: 'Company',
        entityId: 'company-1',
        requestId: 'req-1',
        traceId: 'trace-1',
        metadataJson: '{"field":"name"}',
      },
    });

    expect(service.getById).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('CompanyUpdated');
    expect(fixture.nativeElement.textContent).toContain('admin@betre.local');
  });

  it('loads detail by id on reload', async () => {
    const fixture = await setup();

    expect(service.getById).toHaveBeenCalledWith('audit-1');
    expect(fixture.nativeElement.textContent).toContain('CompanyUpdated');
  });
});
