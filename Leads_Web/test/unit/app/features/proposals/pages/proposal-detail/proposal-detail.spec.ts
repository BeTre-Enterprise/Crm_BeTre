import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { UsersLookupService } from '@core/users/users-lookup.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';

import { ProposalsService } from '@features/proposals/services/proposals.service';
import { ProposalDetailPage } from '@features/proposals/pages/proposal-detail/proposal-detail';
import { authStub, FULL_ACCESS } from '@testing/auth-stub';

describe('ProposalDetailPage', () => {
  let fixture: ComponentFixture<ProposalDetailPage>;
  let proposals: {
    getById: ReturnType<typeof vi.fn>;
    send: ReturnType<typeof vi.fn>;
    accept: ReturnType<typeof vi.fn>;
    reject: ReturnType<typeof vi.fn>;
    createRevision: ReturnType<typeof vi.fn>;
    cancel: ReturnType<typeof vi.fn>;
    remove: ReturnType<typeof vi.fn>;
    restore: ReturnType<typeof vi.fn>;
    hardDelete: ReturnType<typeof vi.fn>;
    versions: ReturnType<typeof vi.fn>;
    agreement: ReturnType<typeof vi.fn>;
  };
  let opportunities: { getById: ReturnType<typeof vi.fn> };

  async function setup(): Promise<void> {
    proposals = {
      getById: vi.fn().mockReturnValue(
        of({
          id: 'proposal-1',
          opportunityId: 'opp-1',
          version: 1,
          status: 'Sent',
          currency: 'BRL',
          finalPrice: 5000,
          items: [{ id: 'item-1', title: 'Discovery', quantity: 1, unitPrice: 5000, total: 5000 }],
        }),
      ),
      send: vi
        .fn()
        .mockReturnValue(of({ id: 'proposal-1', opportunityId: 'opp-1', status: 'Sent' })),
      accept: vi
        .fn()
        .mockReturnValue(of({ id: 'proposal-1', opportunityId: 'opp-1', status: 'Accepted' })),
      reject: vi
        .fn()
        .mockReturnValue(of({ id: 'proposal-1', opportunityId: 'opp-1', status: 'Rejected' })),
      createRevision: vi
        .fn()
        .mockReturnValue(
          of({ id: 'proposal-2', opportunityId: 'opp-1', version: 2, status: 'Draft' }),
        ),
      cancel: vi
        .fn()
        .mockReturnValue(of({ id: 'proposal-1', opportunityId: 'opp-1', status: 'Cancelled' })),
      remove: vi
        .fn()
        .mockReturnValue(of({ id: 'proposal-1', opportunityId: 'opp-1', isDeleted: true })),
      restore: vi
        .fn()
        .mockReturnValue(of({ id: 'proposal-1', opportunityId: 'opp-1', isDeleted: false })),
      hardDelete: vi.fn().mockReturnValue(of(undefined)),
      versions: vi.fn().mockReturnValue(of([])),
      agreement: vi.fn().mockReturnValue(of(null)),
    };
    opportunities = {
      getById: vi.fn().mockReturnValue(of({ id: 'opp-1', title: 'Projeto BI', status: 'Open' })),
    };

    await TestBed.configureTestingModule({
      imports: [ProposalDetailPage],
      providers: [





        provideRouter([{ path: '**', children: [] }]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'proposal-1' }) } },
        },
        { provide: ProposalsService, useValue: proposals },
        { provide: OpportunitiesService, useValue: opportunities },
        { provide: UsersLookupService, useValue: { getOwnerOptions: () => of([]) } },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: AuthService, useValue: authStub({ capabilities: FULL_ACCESS }) },
      ],
    })
      .overrideComponent(ProposalDetailPage, { set: { template: '' } })
      .compileComponents();

    fixture = TestBed.createComponent(ProposalDetailPage);
    fixture.detectChanges();
  }

  it('should load proposal and opportunity context', async () => {
    await setup();

    expect(proposals.getById).toHaveBeenCalledWith('proposal-1');
    expect(opportunities.getById).toHaveBeenCalledWith('opp-1');
  });

  it('should send, accept and reject proposals through commercial flow', async () => {
    await setup();

    (fixture.componentInstance as unknown as { send(): void }).send();
    (fixture.componentInstance as unknown as { accept(): void }).accept();
    (
      fixture.componentInstance as unknown as {
        reject(event: { reason: string; markOpportunityAsLost: boolean }): void;
      }
    ).reject({
      reason: 'Sem budget',
      markOpportunityAsLost: true,
    });

    expect(proposals.send).toHaveBeenCalledWith('proposal-1', {
      sendEmail: false,
      recipients: [],
    });
    expect(proposals.accept).toHaveBeenCalledWith('proposal-1');
    expect(proposals.reject).toHaveBeenCalledWith('proposal-1', {
      reason: 'Sem budget',
      markOpportunityAsLost: true,
    });
  });

  it('abre a versão seguinte em vez de reabrir a enviada', async () => {



    await setup();

    (
      fixture.componentInstance as unknown as { createRevision(reason: string): void }
    ).createRevision('Cliente pediu escopo menor');

    expect(proposals.createRevision).toHaveBeenCalledWith(
      'proposal-1',
      'Cliente pediu escopo menor',
    );
  });

  it('cancela, remove e restaura pelas ações administrativas', async () => {
    await setup();
    const page = fixture.componentInstance as unknown as {
      cancel(reason: string): void;
      remove(reason: string): void;
      restore(): void;
    };

    page.cancel('Cliente adiou o projeto');
    page.remove('Duplicada por engano');
    page.restore();

    expect(proposals.cancel).toHaveBeenCalledWith('proposal-1', 'Cliente adiou o projeto');
    expect(proposals.remove).toHaveBeenCalledWith('proposal-1', 'Duplicada por engano');
    expect(proposals.restore).toHaveBeenCalledWith('proposal-1');
  });

  it('mostra os impedimentos quando a exclusão definitiva é recusada', async () => {


    await setup();
    proposals.hardDelete.mockReturnValue(
      throwError(() => ({
        error: {
          blockers: ['ela foi enviada ao cliente em 10/02/2026 — o documento saiu da empresa'],
          alternative: 'Remova a proposta: ela sai das listas e o histórico continua.',
        },
      })),
    );

    const page = fixture.componentInstance as unknown as {
      hardDelete(reason: string): void;
      deleteBlockers(): readonly string[];
      deleteAlternative(): string;
      hardDeleteOpen: { set(value: boolean): void; (): boolean };
    };


    page.hardDeleteOpen.set(true);
    page.hardDelete('Limpeza');

    expect(page.deleteBlockers()).toHaveLength(1);
    expect(page.deleteAlternative()).toContain('Remova a proposta');


    expect(page.hardDeleteOpen()).toBe(true);
  });

  it('só oferece nova versão para o que já foi apresentado ao cliente', async () => {
    await setup();
    const page = fixture.componentInstance as unknown as {
      canCreateRevision(proposal: Record<string, unknown>): boolean;
      canCancel(proposal: Record<string, unknown>): boolean;
    };

    expect(page.canCreateRevision({ status: 'Draft' })).toBe(false);
    expect(page.canCreateRevision({ status: 'Sent' })).toBe(true);
    expect(page.canCreateRevision({ status: 'Sent', effectiveStatus: 'Expired' })).toBe(true);
    expect(page.canCreateRevision({ status: 'Cancelled' })).toBe(true);


    expect(page.canCancel({ status: 'Accepted' })).toBe(false);
    expect(page.canCancel({ status: 'Rejected' })).toBe(false);
    expect(page.canCancel({ status: 'Sent' })).toBe(true);
  });

  it('busca o acordo comercial apenas quando a proposta foi aceita', async () => {
    await setup();
    expect(proposals.agreement).not.toHaveBeenCalled();

    (fixture.componentInstance as unknown as { accept(): void }).accept();

    expect(proposals.agreement).toHaveBeenCalledWith('opp-1');
  });

  it('should handle invalid transition errors', async () => {
    await setup();
    proposals.accept.mockReturnValue(throwError(() => new Error('invalid')));

    (fixture.componentInstance as unknown as { accept(): void }).accept();

    expect(proposals.accept).toHaveBeenCalledWith('proposal-1');
  });
});
