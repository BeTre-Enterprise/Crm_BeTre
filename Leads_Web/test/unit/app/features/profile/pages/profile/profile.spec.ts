import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';

import { ProfilePage } from '@features/profile/pages/profile/profile';
import { authStub } from '@testing/auth-stub';

describe('ProfilePage', () => {
  let fixture: ComponentFixture<ProfilePage>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProfilePage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({})) },
        },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: ['crm.read', 'users.write', 'lgpd.read'],
            user: {
              id: 'u-1',
              name: 'Allan Ribeiro',
              email: 'allan@betre.local',
              roles: ['Admin'],
              isActive: true,
            },
          }),
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ProfilePage);
    fixture.detectChanges();
  });

  it('should show current account data', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Allan Ribeiro');
    expect(compiled.textContent).toContain('allan@betre.local');
    expect(compiled.textContent).toContain('Informações da conta');
  });
});
