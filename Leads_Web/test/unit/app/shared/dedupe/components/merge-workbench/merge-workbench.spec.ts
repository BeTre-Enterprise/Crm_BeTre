import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';

import type { DuplicateCandidateDto, MergePreviewResult } from '@core/api/generated';
import { ToastService } from '@core/services/toast.service';

import { DedupeMergeService } from '@shared/dedupe/services/dedupe-merge.service';
import type { DedupeEntityType } from '@shared/dedupe/models/dedupe.models';
import { MergeWorkbench } from '@shared/dedupe/components/merge-workbench/merge-workbench';

function candidate(id: string, entityType: DedupeEntityType): DuplicateCandidateDto {
  return {
    id,
    entityType,
    displayName: 'Registro duplicado',
    matchReasons: ['email'],
    createdAt: '2026-05-01T00:00:00Z',
    confidence: 'High',
    recommendedAction: 'Review',
  };
}

function preview(overrides: Partial<MergePreviewResult> = {}): MergePreviewResult {
  return {
    entityType: 'Company',
    winnerId: 'atual-1',
    loserId: 'duplicado-2',
    winnerLabel: 'Cliente SA',
    loserLabel: 'Cliente S.A.',
    fields: [
      {
        field: 'phone',
        winnerValue: '1130000000',
        loserValue: '11999999999',
        strategy: 'preferNonEmpty',
        resultingValue: '1130000000',
        wouldChangeWinner: false,
      },
    ],
    relationships: { activities: 12, notes: 0 },
    blockers: [],
    canMerge: true,
    previewToken: 'token-1',
    ...overrides,
  };
}

describe('MergeWorkbench', () => {
  async function setup(
    options: {
      entityType?: DedupeEntityType;
      previewFn?: ReturnType<typeof vi.fn>;
      mergeFn?: ReturnType<typeof vi.fn>;
      canMerge?: boolean;
    } = {},
  ) {
    const merges = {
      preview: options.previewFn ?? vi.fn().mockReturnValue(of(preview())),
      merge:
        options.mergeFn ??
        vi.fn().mockReturnValue(
          of({
            entityType: options.entityType ?? 'Company',
            winnerId: 'atual-1',
            loserId: 'duplicado-2',
            updatedFields: ['phone'],
            reassignedRelationships: { activities: 12 },
            mergedAt: '2026-05-06T12:00:00Z',
          }),
        ),
      buildConfirmedRequest: vi.fn((loserId: string, token: string | null, strategy: unknown) => ({
        loserId,
        previewToken: token ?? undefined,
        fieldStrategy: strategy,
      })),
    };

    await TestBed.configureTestingModule({
      imports: [MergeWorkbench],
      providers: [


        provideRouter([{ path: '**', children: [] }]),
        { provide: DedupeMergeService, useValue: merges },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    const fixture: ComponentFixture<MergeWorkbench> = TestBed.createComponent(MergeWorkbench);
    fixture.componentRef.setInput('entityType', options.entityType ?? 'Company');
    fixture.componentRef.setInput('currentId', 'atual-1');
    fixture.componentRef.setInput('canMerge', options.canMerge ?? true);
    fixture.componentRef.setInput(
      'candidate',
      candidate('duplicado-2', options.entityType ?? 'Company'),
    );
    fixture.componentInstance.start(candidate('duplicado-2', options.entityType ?? 'Company'));
    fixture.detectChanges();

    return { fixture, merges };
  }

  function confirm(fixture: ComponentFixture<MergeWorkbench>, value = 'MERGE'): void {
    const input = fixture.nativeElement.querySelector('.workbench__confirmation input');
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function execute(fixture: ComponentFixture<MergeWorkbench>): void {
    fixture.nativeElement.querySelector('.ui-button--danger').click();
    fixture.detectChanges();
  }

  it.each(['Lead', 'Company', 'Contact'] as const)(
    'compara e unifica registros de %s',
    async (entityType) => {
      const { fixture, merges } = await setup({ entityType });

      expect(merges.preview).toHaveBeenCalledWith(entityType, 'atual-1', 'duplicado-2', {});

      confirm(fixture);
      execute(fixture);

      expect(merges.merge).toHaveBeenCalledWith(
        entityType,
        'atual-1',
        expect.objectContaining({ loserId: 'duplicado-2', previewToken: 'token-1' }),
      );
    },
  );


  it('deixa inverter quem sobrevive e recalcula o impacto', async () => {
    const { fixture, merges } = await setup();

    fixture.nativeElement.querySelector('.ui-button--secondary').click();
    fixture.detectChanges();

    expect(merges.preview).toHaveBeenLastCalledWith('Company', 'duplicado-2', 'atual-1', {});
    expect(fixture.nativeElement.textContent).toContain('o registro aberto é o que sai');
  });



  it('deixa escolher o valor de cada campo e devolve a escolha à API', async () => {
    const { fixture, merges } = await setup();

    const loserRadio = [...fixture.nativeElement.querySelectorAll('.workbench__choice input')].find(
      (input: HTMLInputElement) => input.parentElement?.textContent?.includes('Do que sai'),
    ) as HTMLInputElement;
    loserRadio.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(merges.preview).toHaveBeenLastCalledWith('Company', 'atual-1', 'duplicado-2', {
      phone: 'loser',
    });

    confirm(fixture);
    execute(fixture);

    expect(merges.merge).toHaveBeenCalledWith(
      'Company',
      'atual-1',
      expect.objectContaining({ fieldStrategy: { phone: 'loser' } }),
    );
  });

  it('mostra o impacto relacional antes de qualquer confirmação', async () => {
    const { fixture } = await setup();

    const impact = fixture.nativeElement.querySelector('.workbench__impact').textContent;
    expect(impact).toContain('12 atividades');

    expect(impact).not.toContain('anotações');
  });

  it('não deixa confirmar o que a API já recusaria', async () => {
    const { fixture } = await setup({
      previewFn: vi
        .fn()
        .mockReturnValue(
          of(
            preview({
              blockers: ['Contatos de empresas diferentes não podem ser unificados.'],
              canMerge: false,
            }),
          ),
        ),
    });

    expect(fixture.nativeElement.querySelector('.workbench__confirmation')).toBeNull();
    expect(fixture.nativeElement.querySelector('.ui-button--danger').disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('empresas diferentes');
  });

  it('não oferece a execução a quem só pode consultar', async () => {
    const { fixture } = await setup({ canMerge: false });

    expect(fixture.nativeElement.querySelector('.ui-button--danger').disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('não executa a unificação');
  });



  it('conflito concorrente recarrega o impacto e exige nova confirmação', async () => {
    const { fixture, merges } = await setup({
      mergeFn: vi.fn().mockReturnValue(throwError(() => ({ status: 409 }))),
    });

    confirm(fixture);
    execute(fixture);

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain(
      'mudou depois que você abriu',
    );
    expect(merges.preview).toHaveBeenCalledTimes(2);
    expect(fixture.nativeElement.querySelector('.ui-button--danger').disabled).toBe(true);
  });

  it('erro não deixa a tela parecendo merge parcial', async () => {
    const { fixture } = await setup({
      mergeFn: vi.fn().mockReturnValue(throwError(() => ({ status: 500 }))),
    });

    confirm(fixture);
    execute(fixture);

    expect(fixture.nativeElement.textContent).toContain('Nenhum registro foi consolidado');
  });

  it('leva ao registro que sobreviveu depois de unificar', async () => {
    const { fixture } = await setup();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    confirm(fixture);
    execute(fixture);

    expect(navigate).toHaveBeenCalledWith(['/app/companies', 'atual-1']);
  });

  it('cancelar não executa nada', async () => {
    const { fixture, merges } = await setup();
    const cancelled = vi.fn();
    fixture.componentInstance.cancelled.subscribe(cancelled);

    confirm(fixture);
    fixture.nativeElement.querySelectorAll('.ui-button--secondary')[1].click();
    fixture.detectChanges();

    expect(merges.merge).not.toHaveBeenCalled();
    expect(cancelled).toHaveBeenCalled();
  });

  it('diz que a operação fica registrada, sem despejar log técnico', async () => {
    const { fixture } = await setup();

    expect(fixture.nativeElement.textContent).toContain('fica registrada na auditoria');
  });
});
