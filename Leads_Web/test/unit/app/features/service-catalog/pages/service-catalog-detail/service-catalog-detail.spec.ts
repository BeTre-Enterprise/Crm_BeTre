import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ActivatedRoute } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { ServiceCatalogService } from '@features/service-catalog/services/service-catalog.service';
import { ServiceCatalogDetailPage } from '@features/service-catalog/pages/service-catalog-detail/service-catalog-detail';
import { authStub } from '@testing/auth-stub';

describe('ServiceCatalogDetailPage', () => {
  let fixture: ComponentFixture<ServiceCatalogDetailPage>;
  let service: {
    getById: ReturnType<typeof vi.fn>;
    deactivate: ReturnType<typeof vi.fn>;
    remove: ReturnType<typeof vi.fn>;
  };
  let toasts: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      getById: vi.fn().mockReturnValue(
        of({
          id: 'svc-1',
          code: 'DEV',
          name: 'Desenvolvimento',
          category: 'Software',
          defaultUnit: 'Hour',
          isActive: true,
        }),
      ),
      deactivate: vi.fn().mockReturnValue(
        of({
          id: 'svc-1',
          code: 'DEV',
          name: 'Desenvolvimento',
          category: 'Software',
          defaultUnit: 'Hour',
          isActive: false,
        }),
      ),
      remove: vi.fn().mockReturnValue(of(void 0)),
    };
    toasts = { success: vi.fn(), error: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [ServiceCatalogDetailPage],
      providers: [





        provideRouter([{ path: '**', children: [] }]),
        { provide: ServiceCatalogService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: ['catalog.read', 'catalog.write'] }),
        },
        { provide: ToastService, useValue: toasts },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: new Map([['id', 'svc-1']]) } },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ServiceCatalogDetailPage);
    fixture.detectChanges();
  });

  it('renders detail data', () => {
    expect(fixture.nativeElement.textContent).toContain('Desenvolvimento');
    expect(fixture.nativeElement.textContent).toContain('Software sob medida');
  });

  it('deactivates item', () => {
    fixture.componentInstance['deactivate']();

    expect(service.deactivate).toHaveBeenCalledWith('svc-1');
  });

  it('sends the reason when deleting', () => {

    fixture.componentInstance['remove']('Cadastrado por engano');

    expect(service.remove).toHaveBeenCalledWith('svc-1', 'Cadastrado por engano');
  });

  it('repeats the API conflict instead of a generic refusal', () => {


    service.remove.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { message: 'Este cadastro esta em uso (2 em itens de proposta).' },
          }),
      ),
    );

    fixture.componentInstance['remove']('Tentativa');

    expect(toasts.error).toHaveBeenCalledWith(
      'Nao foi possivel excluir',
      'Este cadastro esta em uso (2 em itens de proposta).',
    );
  });

  it('keeps delete out of reach without the capability', () => {


    expect(fixture.nativeElement.textContent).not.toContain('Excluir');
  });
});
