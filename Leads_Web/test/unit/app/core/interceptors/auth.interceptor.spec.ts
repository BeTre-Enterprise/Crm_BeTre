import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HttpClient } from '@angular/common/http';

import { AuthService } from '@core/auth/auth.service';

import { authInterceptor } from '@core/interceptors/auth.interceptor';

describe('authInterceptor', () => {
  function setup(token: string | null) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            getTokenSnapshot: () => token,
          },
        },
      ],
    });

    return {
      http: TestBed.inject(HttpClient),
      controller: TestBed.inject(HttpTestingController),
    };
  }

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('should attach bearer token when a session token exists', () => {
    const { http, controller } = setup('jwt-token');

    http.get('/api/v1/users').subscribe();
    const request = controller.expectOne('/api/v1/users');

    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    request.flush({});
  });

  it('should not attach bearer token to login requests', () => {
    const { http, controller } = setup('jwt-token');

    http.post('/api/v1/auth/login', {}).subscribe();
    const request = controller.expectOne('/api/v1/auth/login');

    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });
});
