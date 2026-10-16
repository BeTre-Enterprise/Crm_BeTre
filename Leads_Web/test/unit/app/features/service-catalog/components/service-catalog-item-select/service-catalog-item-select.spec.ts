import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { ServiceCatalogService } from '@features/service-catalog/services/service-catalog.service';
import { ServiceCatalogItemSelect } from '@features/service-catalog/components/service-catalog-item-select/service-catalog-item-select';

describe('ServiceCatalogItemSelect', () => {
  let fixture: ComponentFixture<ServiceCatalogItemSelect>;
  let service: { search: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      search: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'svc-1',
              code: 'DEV',
              name: 'Desenvolvimento',
              category: 'Software',
              defaultUnit: 'Hour',
            },
          ],
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [ServiceCatalogItemSelect],
      providers: [{ provide: ServiceCatalogService, useValue: service }],
    }).compileComponents();

    fixture = TestBed.createComponent(ServiceCatalogItemSelect);
    fixture.detectChanges();
  });

  it('loads active catalog items', () => {
    expect(service.search).toHaveBeenCalledWith(
      expect.objectContaining({ isActive: true, pageSize: 100 }),
    );
    (fixture.nativeElement.querySelector('.listbox__trigger') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('DEV - Desenvolvimento');
  });
});
