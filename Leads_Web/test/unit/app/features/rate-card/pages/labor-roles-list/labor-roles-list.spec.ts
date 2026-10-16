import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';

import { RateCardService } from '@features/rate-card/services/rate-card.service';
import { LaborRolesListPage } from '@features/rate-card/pages/labor-roles-list/labor-roles-list';
import { authStub } from '@testing/auth-stub';

describe('LaborRolesListPage', () => {
  let service: {
    searchLaborRoles: ReturnType<typeof vi.fn>;
    activateLaborRole: ReturnType<typeof vi.fn>;
  };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;

  async function setup(canWrite = true): Promise<ComponentFixture<LaborRolesListPage>> {
    TestBed.resetTestingModule();
    queryParams = new BehaviorSubject(convertToParamMap({}));
    service = {
      activateLaborRole: vi.fn(),
      searchLaborRoles: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'role-1',
              name: 'Dev .NET',
              level: 'Senior',
              isActive: true,
              createdAt: '2026-01-01T00:00:00Z',
            },
          ],
          total: 1,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [LaborRolesListPage],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        { provide: RateCardService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: canWrite ? ['catalog.read', 'catalog.write'] : ['catalog.read'],
          }),
        },
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: queryParams.value },
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(LaborRolesListPage);
    fixture.detectChanges();
    return fixture;
  }

  it('renders labor roles', async () => {
    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('Dev .NET');
    expect(fixture.nativeElement.textContent).toContain('Senior');
  });

  it('passes filters from query params', async () => {
    await setup();
    queryParams.next(convertToParamMap({ query: 'dev', isActive: 'true' }));

    expect(service.searchLaborRoles).toHaveBeenLastCalledWith(
      expect.objectContaining({ query: 'dev', isActive: true }),
    );
  });

  it('hides write action for read-only users', async () => {
    const fixture = await setup(false);

    expect(fixture.nativeElement.textContent).not.toContain('Novo papel');
  });

  it('offers reactivation only for inactive roles', async () => {


    const fixture = await setup();
    expect(fixture.nativeElement.textContent).not.toContain('Reativar');

    service.searchLaborRoles.mockReturnValueOnce(
      of({
        items: [
          {
            id: 'role-2',
            name: 'Dev fora de linha',
            level: 'Pleno',
            isActive: false,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
        total: 1,
      }),
    );
    queryParams.next(convertToParamMap({ isActive: 'false' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Reativar');
  });

  it('reactivates in place, without leaving the list', async () => {
    const fixture = await setup();
    service.searchLaborRoles.mockReturnValueOnce(
      of({
        items: [
          {
            id: 'role-2',
            name: 'Dev fora de linha',
            isActive: false,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
        total: 1,
      }),
    );
    queryParams.next(convertToParamMap({ isActive: 'false' }));
    fixture.detectChanges();

    service.activateLaborRole.mockReturnValue(
      of({
        id: 'role-2',
        name: 'Dev fora de linha',
        isActive: true,
        createdAt: '2026-01-01T00:00:00Z',
      }),
    );

    const buttons = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ) as HTMLButtonElement[];
    buttons.find((button) => button.textContent?.includes('Reativar'))?.click();
    fixture.detectChanges();

    expect(service.activateLaborRole).toHaveBeenCalledWith('role-2');


    expect(fixture.nativeElement.textContent).toContain('Dev fora de linha');
    expect(fixture.nativeElement.textContent).not.toContain('Reativar');
  });

  it('hides reactivation from read-only users', async () => {
    const fixture = await setup(false);
    service.searchLaborRoles.mockReturnValueOnce(
      of({
        items: [
          {
            id: 'role-3',
            name: 'Papel inativo',
            isActive: false,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
        total: 1,
      }),
    );
    queryParams.next(convertToParamMap({ isActive: 'false' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Reativar');
  });

  it('shows api error', async () => {
    const fixture = await setup();
    service.searchLaborRoles.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({ query: 'fail' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Não foi possível carregar');
  });
});
