import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { provideRouter } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { UsersListPage } from '@features/admin-users/pages/users-list/users-list';
import { AdminUsersService } from '@features/admin-users/services/admin-users.service';

describe('UsersListPage', () => {
  let service: { search: ReturnType<typeof vi.fn> };
  let queryParams: BehaviorSubject<ReturnType<typeof convertToParamMap>>;

  async function setup(): Promise<ComponentFixture<UsersListPage>> {
    TestBed.resetTestingModule();
    queryParams = new BehaviorSubject(convertToParamMap({}));
    service = {
      search: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'user-1',
              name: 'Admin Local',
              email: 'admin@betre.local',
              roles: ['Admin'],
              isActive: true,
              createdAt: '2026-05-01T00:00:00Z',
            },
          ],
          total: 1,
          page: 1,
          pageSize: 20,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [UsersListPage],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        { provide: AdminUsersService, useValue: service },
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: queryParams.asObservable(),
            snapshot: { queryParamMap: queryParams.value },
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(UsersListPage);
    fixture.detectChanges();
    return fixture;
  }

  it('renders users and roles', async () => {
    const fixture = await setup();

    expect(fixture.nativeElement.textContent).toContain('Admin Local');
    expect(fixture.nativeElement.textContent).toContain('admin@betre.local');
    expect(fixture.nativeElement.textContent).toContain('Admin');
  });

  it('passes query params as filters', async () => {
    await setup();
    queryParams.next(convertToParamMap({ query: 'admin', isActive: 'true', role: 'Admin' }));

    expect(service.search).toHaveBeenLastCalledWith(
      expect.objectContaining({ query: 'admin', isActive: true, role: 'Admin' }),
    );
  });

  it('shows api error', async () => {
    const fixture = await setup();
    service.search.mockReturnValueOnce(throwError(() => new Error('api')));
    queryParams.next(convertToParamMap({ query: 'fail' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Não foi possível carregar');
  });
});
