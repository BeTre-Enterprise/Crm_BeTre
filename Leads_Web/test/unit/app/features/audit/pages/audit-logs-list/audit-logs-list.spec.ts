import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { provideRouter } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { AuditLogsService } from '@features/audit/services/audit-logs.service';
import { AuditLogsListPage } from '@features/audit/pages/audit-logs-list/audit-logs-list';

describe('AuditLogsListPage', () => {
  let service: { search: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;

  async function setup(): Promise<ComponentFixture<AuditLogsListPage>> {
    TestBed.resetTestingModule();
    queryParams = new BehaviorSubject(convertToParamMap({}));
    service = {
      search: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'audit-1',
              occurredAt: '2026-05-14T10:00:00Z',
              actorEmail: 'admin@betre.local',
              action: 'CompanyUpdated',
              entityType: 'Company',
              entityId: 'company-1',
              requestId: 'req-1',
              traceId: 'trace-1',
            },
          ],
          total: 1,
          page: 1,
          pageSize: 20,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [AuditLogsListPage],
      providers: [
        provideRouter([]),
        { provide: AuditLogsService, useValue: service },
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: queryParams.value },
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(AuditLogsListPage);
    fixture.detectChanges();
    return fixture;
  }

  it('renders audit rows', async () => {
    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('CompanyUpdated');
    expect(fixture.nativeElement.textContent).toContain('admin@betre.local');
  });

  it('passes query params as filters', async () => {
    await setup();
    queryParams.next(
      convertToParamMap({
        entityType: 'Company',
        action: 'Update',
        actorUserId: 'user-1',
        from: '2026-05-01',
        to: '2026-05-14',
      }),
    );

    expect(service.search).toHaveBeenLastCalledWith(
      expect.objectContaining({
        entityType: 'Company',
        action: 'Update',
        actorUserId: 'user-1',
        from: '2026-05-01',
        to: '2026-05-14',
      }),
    );
  });

  it('navigates to detail preserving row state', async () => {
    const fixture = await setup();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture.nativeElement.querySelector('app-audit-log-row app-action-button button').click();

    expect(navigate).toHaveBeenCalledWith(
      ['/app/audit-logs', 'audit-1'],
      expect.objectContaining({ state: expect.objectContaining({ auditLog: expect.any(Object) }) }),
    );
  });






  it('announces which column the table is sorted by', async () => {
    const fixture = await setup();
    const headers = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('th[app-sortable-header]'),
    );

    expect(headers).toHaveLength(4);

    expect(headers[0]?.getAttribute('aria-sort')).toBe('descending');
    expect(headers.slice(1).map((header) => header.getAttribute('aria-sort'))).toEqual([
      'none',
      'none',
      'none',
    ]);
  });

  it('sorts a newly clicked column ascending instead of flipping the current direction', async () => {
    const fixture = await setup();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);


    const actorHeader = (fixture.nativeElement as HTMLElement).querySelectorAll(
      'th[app-sortable-header]',
    )[2];
    actorHeader?.querySelector('button')?.click();

    expect(navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ sortBy: 'actorEmail', sortDir: 'asc' }),
      }),
    );
  });

  it('shows api error', async () => {
    const fixture = await setup();
    service.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({ action: 'fail' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Não foi possível carregar');
  });
});
