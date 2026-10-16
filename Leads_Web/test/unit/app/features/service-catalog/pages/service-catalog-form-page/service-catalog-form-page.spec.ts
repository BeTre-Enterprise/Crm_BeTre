import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { ToastService } from '@core/services/toast.service';

import { ServiceCatalogService } from '@features/service-catalog/services/service-catalog.service';
import { ServiceCatalogFormPage } from '@features/service-catalog/pages/service-catalog-form-page/service-catalog-form-page';

describe('ServiceCatalogFormPage', () => {
  let service: {
    getById: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
  };

  async function setup(
    id: string | null = null,
  ): Promise<ComponentFixture<ServiceCatalogFormPage>> {
    service = {
      getById: vi.fn().mockReturnValue(
        of({
          id: 'svc-1',
          code: 'DEV',
          name: 'Desenvolvimento',
          category: 'Software',
          defaultUnit: 'Hour',
        }),
      ),
      create: vi.fn().mockReturnValue(of({ id: 'svc-new' })),
      update: vi.fn().mockReturnValue(of({ id: 'svc-1' })),
    };

    await TestBed.configureTestingModule({
      imports: [ServiceCatalogFormPage],
      providers: [
        { provide: ServiceCatalogService, useValue: service },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: Router, useValue: { navigate: vi.fn() } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: { get: () => id } } },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(ServiceCatalogFormPage);
    fixture.detectChanges();
    return fixture;
  }

  it('creates item', async () => {
    const fixture = await setup();

    fixture.componentInstance['save']({
      code: 'DEV',
      name: 'Desenvolvimento',
      category: 'Software',
      defaultUnit: 'Hour',
    });

    expect(service.create).toHaveBeenCalled();
  });

  it('updates item', async () => {
    const fixture = await setup('svc-1');

    fixture.componentInstance['save']({
      code: 'DEV',
      name: 'Desenvolvimento',
      category: 'Software',
      defaultUnit: 'Hour',
    });

    expect(service.update).toHaveBeenCalledWith('svc-1', expect.any(Object));
  });

  it('shows save error', async () => {
    const fixture = await setup();
    service.create.mockReturnValueOnce(throwError(() => new Error('api')));

    fixture.componentInstance['save']({
      code: 'DEV',
      name: 'Desenvolvimento',
      category: 'Software',
      defaultUnit: 'Hour',
    });

    expect(fixture.componentInstance['formErrors']()).toContain(
      'Não foi possível salvar o serviço do catálogo.',
    );
  });
});
