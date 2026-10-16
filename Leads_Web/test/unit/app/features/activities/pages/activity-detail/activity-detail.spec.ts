import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { ActivitiesService } from '@features/activities/services/activities.service';
import { ActivityDetailPage } from '@features/activities/pages/activity-detail/activity-detail';
import { authStub } from '@testing/auth-stub';

describe('ActivityDetailPage', () => {
  let fixture: ComponentFixture<ActivityDetailPage>;
  let service: {
    getById: ReturnType<typeof vi.fn>;
    complete: ReturnType<typeof vi.fn>;
    cancel: ReturnType<typeof vi.fn>;
    start: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
  };
  let toast: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      getById: vi.fn().mockReturnValue(
        of({
          id: 'act-1',
          type: 'Call',
          status: 'Open',
          subject: 'Follow-up comercial',
          body: 'Retornar com proposta revisada.',
          dueAt: '2026-05-26T12:00:00Z',
          ownerUserId: 'user-1',
          opportunityId: 'opp-1',
          opportunityTitle: 'App mobile',
        }),
      ),
      complete: vi.fn().mockReturnValue(
        of({
          id: 'act-1',
          type: 'Call',
          status: 'Done',
          subject: 'Follow-up comercial',
          completedAt: '2026-05-26T13:00:00Z',
        }),
      ),
      cancel: vi.fn().mockReturnValue(
        of({
          id: 'act-1',
          type: 'Call',
          status: 'Cancelled',
          subject: 'Follow-up comercial',
          cancelledAt: '2026-05-26T13:00:00Z',
          cancellationReason: 'Cliente adiou o projeto.',
        }),
      ),
      start: vi
        .fn()
        .mockReturnValue(
          of({ id: 'act-1', type: 'Call', status: 'InProgress', subject: 'Follow-up comercial' }),
        ),
      delete: vi.fn().mockReturnValue(of(undefined)),
    };
    toast = { success: vi.fn(), error: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [ActivityDetailPage],
      providers: [
        provideRouter([]),
        { provide: ActivitiesService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: ['activities.read', 'activities.write', 'activities.complete'],
          }),
        },
        { provide: ToastService, useValue: toast },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'act-1' }) } },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ActivityDetailPage);
    fixture.detectChanges();
  });

  it('renders activity detail loaded by id', () => {
    expect(service.getById).toHaveBeenCalledWith('act-1');
    expect(fixture.nativeElement.textContent).toContain('Follow-up comercial');
    expect(fixture.nativeElement.textContent).toContain('App mobile');
  });

  it('completes an open activity recording the outcome', () => {


    fixture.componentInstance['completeWith']({
      reasonId: 'NoAnswer',
      detail: 'Caixa postal nas duas tentativas.',
    });

    expect(service.complete).toHaveBeenCalledWith(
      'act-1',
      'NoAnswer',
      'Caixa postal nas duas tentativas.',
    );
    expect(toast.success).toHaveBeenCalled();
  });

  it('cancels an activity without deleting it', () => {
    fixture.componentInstance['cancelWith']('Cliente adiou o projeto.');

    expect(service.cancel).toHaveBeenCalledWith('act-1', 'Cliente adiou o projeto.');
    expect(service.delete).not.toHaveBeenCalled();
  });

  it('closes delete dialog and returns to agenda after deletion', () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture.componentInstance['deleteOpen'].set(true);

    fixture.componentInstance['deleteActivity']();

    expect(fixture.componentInstance['deleteOpen']()).toBe(false);
    expect(service.delete).toHaveBeenCalledWith('act-1');
    expect(navigate).toHaveBeenCalledWith(['/app/activities/my-agenda'], { replaceUrl: true });
  });
});
