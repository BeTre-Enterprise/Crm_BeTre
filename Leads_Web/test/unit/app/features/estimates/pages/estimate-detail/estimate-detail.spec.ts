import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { ProposalsService } from '@features/proposals/services/proposals.service';
import { EntityAttachmentsService } from '@shared/entity-context/services/entity-attachments.service';
import { EntityNotesService } from '@shared/entity-context/services/entity-notes.service';
import { EntityTimelineService } from '@shared/entity-context/services/timeline.service';

import type { EstimateDetailsDto } from '@features/estimates/models/estimates.models';
import { EstimatesService } from '@features/estimates/services/estimates.service';
import { EstimateDetailPage } from '@features/estimates/pages/estimate-detail/estimate-detail';
import { authStub } from '@testing/auth-stub';

describe('EstimateDetailPage', () => {
  let fixture: ComponentFixture<EstimateDetailPage>;
  let estimates: {
    getById: ReturnType<typeof vi.fn>;
    approve: ReturnType<typeof vi.fn>;
    clone: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
    reorderLines: ReturnType<typeof vi.fn>;
  };
  let proposals: { createFromEstimate: ReturnType<typeof vi.fn> };

  const estimate: EstimateDetailsDto = {
    id: 'estimate-1',
    opportunityId: 'opp-1',
    version: 2,
    status: 'Draft' as const,
    currency: 'BRL',
    totalCost: 1000,
    grossPrice: 1300,
    discountAmount: 100,
    adjustmentAmount: 50,
    finalPrice: 1250,
    lines: [
      {
        id: 'line-1',
        description: 'Descoberta',
        laborRoleName: 'Dev Senior',
        hours: 4,
        lineTotal: 400,
      },
      {
        id: 'line-2',
        description: 'Entrega',
        laborRoleName: 'Dev Senior',
        hours: 4,
        lineTotal: 400,
      },
      {
        id: 'line-3',
        description: 'Suporte',
        laborRoleName: 'Dev Senior',
        hours: 2,
        lineTotal: 200,
      },
    ],
    assumptions: [{ id: 'a1', text: 'Cliente fornece acessos' }],
    outOfScope: [{ id: 'o1', text: 'Suporte 24x7' }],
    totalHours: 10,
    markupPercent: 30,
    rowVersion: 'AAAAAAAAB9E=',
  };

  beforeEach(async () => {
    estimates = {
      getById: vi.fn().mockReturnValue(of(estimate)),
      approve: vi.fn().mockReturnValue(of({ ...estimate, status: 'Approved' as const })),
      clone: vi.fn().mockReturnValue(of({ ...estimate, id: 'estimate-2', status: 'Draft' })),
      delete: vi.fn().mockReturnValue(of(undefined)),
      reorderLines: vi.fn().mockImplementation((_id: string, lineIds: readonly string[]) =>
        of({
          ...estimate,
          rowVersion: 'AAAAAAAAB9I=',
          lines: lineIds.map((id) => estimate.lines!.find((line) => line.id === id)!),
        }),
      ),
    };
    proposals = { createFromEstimate: vi.fn().mockReturnValue(of({ id: 'proposal-1' })) };

    await TestBed.configureTestingModule({
      imports: [EstimateDetailPage],
      providers: [
        provideRouter([{ path: 'app/estimates/:id', component: EstimateDetailPage }]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'estimate-1' }) } },
        },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: [
              'estimates.read',
              'estimates.write',
              'estimates.approve',
              'estimates.delete',
              'proposals.write',
            ],
          }),
        },
        { provide: EstimatesService, useValue: estimates },
        { provide: ProposalsService, useValue: proposals },
        {
          provide: OpportunitiesService,
          useValue: {
            getByIdSilently: () => of({ ownerUserId: 'owner-1', title: 'Portal do cliente' }),
          },
        },
        {
          provide: UsersLookupService,
          useValue: {
            getOwnerOptions: () =>
              of([{ id: 'owner-1', label: 'Maria Comercial', email: '', roles: [] }]),
          },
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: EntityTimelineService, useValue: { list: () => of({ items: [], total: 0 }) } },
        { provide: EntityNotesService, useValue: { list: () => of({ items: [], total: 0 }) } },
        {
          provide: EntityAttachmentsService,
          useValue: {
            list: () => of({ items: [], total: 0 }),
            policy: () =>
              of({
                maxFileSizeBytes: 10 * 1024 * 1024,
                allowedExtensions: ['.pdf'],
                allowedContentTypes: ['application/pdf'],
              }),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EstimateDetailPage);
    fixture.detectChanges();
  });

  it('should render detail, lines and commercial pricing', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Estimativa #2');
    expect(text).toContain('Descoberta');
    expect(text).toContain('Cliente fornece acessos');
    expect(text).toContain('Preço comercial');
  });

  it('names the deal instead of showing its id', () => {

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Portal do cliente');
    expect(text).not.toContain('opp-1');
  });

  it('shows the total hours the API sent, without summing again', () => {

    expect(fixture.componentInstance['totalHours']({ ...estimate, totalHours: 42 })).toBe(42);
  });

  it('approves sending the loaded version', () => {


    fixture.componentInstance['approve']();

    expect(estimates.approve).toHaveBeenCalledWith('estimate-1', 'AAAAAAAAB9E=');
  });

  it('clones the estimate', () => {
    fixture.componentInstance['clone']();

    expect(estimates.clone).toHaveBeenCalledWith('estimate-1');
  });

  it('offers the next step only once the estimate is frozen', () => {


    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Gerar proposta');

    estimates.getById.mockReturnValue(of({ ...estimate, status: 'Approved' as const }));
    fixture.componentInstance['load']();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Gerar proposta');
    expect(text).toContain('Estimativa aprovada.');



    expect(text).not.toContain('Excluir');
  });

  it('generates the proposal from the estimate', () => {
    estimates.getById.mockReturnValue(of({ ...estimate, status: 'Approved' as const }));
    fixture.componentInstance['load']();
    fixture.detectChanges();

    fixture.componentInstance['createProposal']();

    expect(proposals.createFromEstimate).toHaveBeenCalledWith({ estimateId: 'estimate-1' });
  });

  function descriptions(): readonly string[] {
    return Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.estimate-line > div > strong'),
    ).map((element) => element.textContent?.trim() ?? '');
  }

  it('reorders with the keyboard, sending the full sequence and the version', () => {


    fixture.componentInstance['move'](estimate.lines![2], 'top');
    fixture.detectChanges();

    expect(estimates.reorderLines).toHaveBeenCalledWith(
      'estimate-1',
      ['line-3', 'line-1', 'line-2'],
      'AAAAAAAAB9E=',
    );
    expect(descriptions()).toEqual(['Suporte', 'Descoberta', 'Entrega']);
  });

  it('reaches any order using only up and down', () => {


    fixture.componentInstance['move'](estimate.lines![0], 'down');
    fixture.detectChanges();

    expect(descriptions()).toEqual(['Entrega', 'Descoberta', 'Suporte']);
  });

  it('restores the previous order when the API refuses', () => {


    estimates.reorderLines.mockReturnValueOnce(
      throwError(
        () => new HttpErrorResponse({ status: 409, error: { message: 'Registro alterado.' } }),
      ),
    );

    fixture.componentInstance['move'](estimate.lines![0], 'bottom');
    fixture.detectChanges();

    expect(descriptions()).toEqual(['Descoberta', 'Entrega', 'Suporte']);
  });

  it('takes the version from the API response, so the next move does not conflict', () => {
    fixture.componentInstance['move'](estimate.lines![0], 'down');
    fixture.detectChanges();
    fixture.componentInstance['move'](estimate.lines![0], 'down');

    expect(estimates.reorderLines).toHaveBeenLastCalledWith(
      'estimate-1',
      expect.any(Array),
      'AAAAAAAAB9I=',
    );
  });

  it('reorders by dropping one line onto another', () => {
    const dataTransfer = { setData: vi.fn(), effectAllowed: '', dropEffect: '' };
    const dragEvent = (): DragEvent =>
      ({ dataTransfer, preventDefault: vi.fn() }) as unknown as DragEvent;

    fixture.componentInstance['startDrag'](dragEvent(), estimate.lines![2]);
    fixture.componentInstance['drop'](dragEvent(), estimate.lines![0]);
    fixture.detectChanges();

    expect(dataTransfer.setData).toHaveBeenCalledWith('text/plain', 'line-3');
    expect(descriptions()).toEqual(['Suporte', 'Descoberta', 'Entrega']);
  });

  it('does not start a drag when reordering is not available', () => {
    estimates.getById.mockReturnValue(of({ ...estimate, status: 'Approved' as const }));
    fixture.componentInstance['load']();
    fixture.detectChanges();

    const preventDefault = vi.fn();
    fixture.componentInstance['startDrag'](
      { dataTransfer: { setData: vi.fn() }, preventDefault } as unknown as DragEvent,
      estimate.lines![0],
    );

    expect(preventDefault).toHaveBeenCalled();
    expect(estimates.reorderLines).not.toHaveBeenCalled();
  });

  it('does not offer reordering once the estimate is approved', () => {

    estimates.getById.mockReturnValue(of({ ...estimate, status: 'Approved' as const }));
    fixture.componentInstance['load']();
    fixture.detectChanges();

    expect(fixture.componentInstance['canReorder']()).toBe(false);
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Arraste pela alça');
  });

  it('names the line in the move button label', () => {

    const label = (fixture.nativeElement as HTMLElement)
      .querySelector('[aria-label^="Mover para cima"]')
      ?.getAttribute('aria-label');

    expect(label).toContain('Descoberta');
  });

  it('should close delete dialog and return to estimates after deletion', () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture.componentInstance['deleteOpen'].set(true);

    fixture.componentInstance['deleteEstimate']();

    expect(fixture.componentInstance['deleteOpen']()).toBe(false);
    expect(estimates.delete).toHaveBeenCalledWith('estimate-1');
    expect(navigate).toHaveBeenCalledWith(['/app/estimates'], { replaceUrl: true });
  });
});
