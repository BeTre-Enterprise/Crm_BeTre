import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { ToastService } from '@core/services/toast.service';

import { AdminOpportunityStagesService } from '@features/admin-opportunity-stages/services/admin-opportunity-stages.service';
import { OpportunityStageDetailPage } from '@features/admin-opportunity-stages/pages/opportunity-stage-detail/opportunity-stage-detail';

describe('OpportunityStageDetailPage', () => {
  let fixture: ComponentFixture<OpportunityStageDetailPage>;
  let service: {
    getById: ReturnType<typeof vi.fn>;
    deactivate: ReturnType<typeof vi.fn>;
    activate: ReturnType<typeof vi.fn>;
  };
  let toast: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      getById: vi.fn().mockReturnValue(
        of({
          id: 'stage-1',
          name: 'Diagnostico',
          sortOrder: 10,
          isActive: true,
          createdAt: '2026-05-01T00:00:00Z',
        }),
      ),
      deactivate: vi.fn().mockReturnValue(
        of({
          id: 'stage-1',
          name: 'Diagnostico',
          sortOrder: 10,
          isActive: false,
          createdAt: '2026-05-01T00:00:00Z',
        }),
      ),
      activate: vi.fn().mockReturnValue(
        of({
          id: 'stage-1',
          name: 'Diagnostico',
          sortOrder: 10,
          isActive: true,
          createdAt: '2026-05-01T00:00:00Z',
        }),
      ),
    };
    toast = { success: vi.fn(), error: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [OpportunityStageDetailPage],
      providers: [
        provideRouter([]),
        { provide: AdminOpportunityStagesService, useValue: service },
        { provide: ToastService, useValue: toast },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'stage-1' }) } },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(OpportunityStageDetailPage);
    fixture.detectChanges();
  });

  it('renders stage detail loaded by id', () => {
    expect(service.getById).toHaveBeenCalledWith('stage-1');
    expect(fixture.nativeElement.textContent).toContain('Diagnostico');
    expect(fixture.nativeElement.textContent).toContain('Ordem 10');
  });

  it('deactivates active stage', () => {
    fixture.componentInstance['deactivate']();

    expect(service.deactivate).toHaveBeenCalledWith('stage-1');
    expect(toast.success).toHaveBeenCalled();
  });

  it('activates inactive stage', () => {
    fixture.componentInstance['activate']();

    expect(service.activate).toHaveBeenCalledWith('stage-1');
    expect(toast.success).toHaveBeenCalled();
  });
});
