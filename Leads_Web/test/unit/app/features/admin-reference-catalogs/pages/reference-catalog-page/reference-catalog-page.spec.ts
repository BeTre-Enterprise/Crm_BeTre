import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { BehaviorSubject } from 'rxjs';
import { vi } from 'vitest';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { authStub } from '@testing/auth-stub';

import { ReferenceCatalogsService } from '@features/admin-reference-catalogs/services/reference-catalogs.service';
import { ReferenceCatalogPage } from '@features/admin-reference-catalogs/pages/reference-catalog-page/reference-catalog-page';

function item(overrides: Record<string, unknown> = {}) {
  return {
    id: 'source-1',
    code: 'indicacao',
    name: 'Indicação',
    description: 'Cliente ou parceiro que indicou.',
    sortOrder: 30,
    isActive: true,
    createdAt: '2026-05-01T00:00:00Z',
    ...overrides,
  };
}

type Mock = ReturnType<typeof vi.fn>;

interface CatalogsStub {
  list: Mock;
  create: Mock;
  update: Mock;
  activate: Mock;
  deactivate: Mock;
  remove: Mock;
  reorder: Mock;
}

interface ToastsStub {
  success: Mock;
  error: Mock;
  info: Mock;
}

interface Harness {
  fixture: import('@angular/core/testing').ComponentFixture<ReferenceCatalogPage>;
  catalogs: CatalogsStub;
  toasts: ToastsStub;
  params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
}

async function setup(
  options: {
    slug?: string;
    items?: readonly unknown[];
    capabilities?: readonly string[];
    overrides?: Partial<CatalogsStub>;
  } = {},
): Promise<Harness> {
  const slug = options.slug ?? 'commercial-sources';
  const params = new BehaviorSubject(convertToParamMap({ catalog: slug }));

  const catalogs: CatalogsStub = {
    list: vi.fn().mockReturnValue(of(options.items ?? [item()])),
    create: vi.fn().mockReturnValue(of(item())),
    update: vi.fn().mockReturnValue(of(item())),
    activate: vi.fn().mockReturnValue(of(item({ isActive: true }))),
    deactivate: vi.fn().mockReturnValue(of(item({ isActive: false }))),
    remove: vi.fn().mockReturnValue(of(undefined)),
    reorder: vi.fn().mockReturnValue(of(options.items ?? [item()])),
    ...options.overrides,
  };

  const toasts: ToastsStub = { success: vi.fn(), error: vi.fn(), info: vi.fn() };

  await TestBed.configureTestingModule({
    imports: [ReferenceCatalogPage],
    providers: [
      provideHttpClient(),
      provideRouter([]),
      { provide: ReferenceCatalogsService, useValue: catalogs },
      { provide: ToastService, useValue: toasts },
      {
        provide: AuthService,
        useValue: authStub({
          capabilities: (options.capabilities ?? [
            'pipeline-config.read',
            'pipeline-config.write',
            'pipeline-config.delete',
          ]) as never,
        }),
      },
      {
        provide: ActivatedRoute,
        useValue: {
          paramMap: params.asObservable(),
          snapshot: { paramMap: convertToParamMap({ catalog: slug }) },
        },
      },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(ReferenceCatalogPage);
  fixture.detectChanges();
  return { fixture, catalogs, toasts, params };
}

describe('ReferenceCatalogPage', () => {
  it('loads the catalog named by the route', async () => {
    const { catalogs, fixture } = await setup({ slug: 'opportunity-loss-reasons' });

    expect(catalogs.list).toHaveBeenCalledWith('opportunity-loss-reasons');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Motivos de perda');
  });

  it('reloads when the route moves to another catalog', async () => {


    const { catalogs, params, fixture } = await setup();

    params.next(convertToParamMap({ catalog: 'opportunity-stages' }));
    fixture.detectChanges();

    expect(catalogs.list).toHaveBeenCalledWith('opportunity-stages');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Etapas do funil');
  });

  it('explains the dependency the API named when a delete is refused', async () => {


    const conflict = new HttpErrorResponse({
      status: 409,
      error: { code: 'reference_in_use', message: 'Este cadastro esta em uso (3 em leads).' },
    });

    const { fixture, catalogs, toasts } = await setup({
      overrides: { remove: vi.fn().mockReturnValue(throwError(() => conflict)) },
    });

    const page = fixture.componentInstance as unknown as {
      requestDelete(value: unknown): void;
      confirmDelete(): void;
    };
    page.requestDelete(item());
    page.confirmDelete();

    expect(catalogs.remove).toHaveBeenCalled();
    expect(toasts.error).toHaveBeenCalledWith(
      'Não foi possível excluir',
      'Este cadastro esta em uso (3 em leads).',
    );
  });

  it('keeps the row on screen when the delete is refused', async () => {
    const conflict = new HttpErrorResponse({ status: 409, error: { message: 'em uso' } });
    const { fixture } = await setup({
      overrides: { remove: vi.fn().mockReturnValue(throwError(() => conflict)) },
    });

    const page = fixture.componentInstance as unknown as {
      requestDelete(value: unknown): void;
      confirmDelete(): void;
      visible(): readonly { id: string }[];
    };
    page.requestDelete(item());
    page.confirmDelete();
    fixture.detectChanges();

    expect(page.visible().map((row) => row.id)).toContain('source-1');
  });

  it('never offers delete to a session without the capability', async () => {


    const { fixture } = await setup({
      capabilities: ['pipeline-config.read', 'pipeline-config.write'],
    });

    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Excluir');
  });

  it('never offers create or edit to a read-only session', async () => {
    const { fixture } = await setup({ capabilities: ['pipeline-config.read'] });
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).not.toContain('Editar');
    expect(text).not.toContain('Inativar');
    expect(text).toContain('Indicação');
  });

  it('filters by situation without hiding the inactive row from the full list', async () => {


    const { fixture } = await setup({
      items: [item(), item({ id: 'source-2', name: 'Feira', code: 'feira', isActive: false })],
    });

    const page = fixture.componentInstance as unknown as {
      setFilter(value: 'all' | 'active' | 'inactive'): void;
      visible(): readonly { id: string }[];
    };

    expect(page.visible().map((row) => row.id)).toEqual(['source-1', 'source-2']);

    page.setFilter('active');
    expect(page.visible().map((row) => row.id)).toEqual(['source-1']);

    page.setFilter('inactive');
    expect(page.visible().map((row) => row.id)).toEqual(['source-2']);
  });

  it('searches by name, code and description', async () => {
    const { fixture } = await setup({
      items: [item(), item({ id: 'source-2', name: 'Feira', code: 'evento', description: null })],
    });

    const page = fixture.componentInstance as unknown as {
      setSearch(value: string): void;
      visible(): readonly { id: string }[];
    };

    page.setSearch('evento');
    expect(page.visible().map((row) => row.id)).toEqual(['source-2']);

    page.setSearch('indicou');
    expect(page.visible().map((row) => row.id)).toEqual(['source-1']);
  });

  it('refuses to reorder a filtered list', async () => {


    const { fixture } = await setup({ slug: 'opportunity-stages' });

    const page = fixture.componentInstance as unknown as {
      canReorder(): boolean;
      setSearch(value: string): void;
    };

    expect(page.canReorder()).toBe(true);
    page.setSearch('qualquer');
    expect(page.canReorder()).toBe(false);
  });

  it('restores the previous order when the server refuses the reorder', async () => {
    const { fixture, catalogs, toasts } = await setup({
      slug: 'opportunity-stages',
      items: [
        item({ id: 'stage-1', name: 'Prospecção', sortOrder: 1, code: null }),
        item({ id: 'stage-2', name: 'Proposta', sortOrder: 2, code: null }),
      ],
      overrides: {
        reorder: vi.fn().mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 }))),
      },
    });

    const page = fixture.componentInstance as unknown as {
      move(value: { id: string }, offset: -1 | 1): void;
      visible(): readonly { id: string }[];
    };

    page.move({ id: 'stage-2' }, -1);

    expect(catalogs.reorder).toHaveBeenCalledWith(['stage-2', 'stage-1']);
    expect(page.visible().map((row) => row.id)).toEqual(['stage-1', 'stage-2']);
    expect(toasts.error).toHaveBeenCalled();
  });

  it('only reorders stages, and only through the stage endpoint', async () => {
    const { fixture, catalogs } = await setup({ slug: 'commercial-sources' });

    expect(
      (fixture.componentInstance as unknown as { canReorder(): boolean }).canReorder(),
    ).toBe(false);
    expect(catalogs.reorder).not.toHaveBeenCalled();
  });
});
