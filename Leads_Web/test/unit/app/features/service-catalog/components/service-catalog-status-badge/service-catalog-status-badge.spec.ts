import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ServiceCatalogStatusBadge } from '@features/service-catalog/components/service-catalog-status-badge/service-catalog-status-badge';

describe('ServiceCatalogStatusBadge', () => {
  let fixture: ComponentFixture<ServiceCatalogStatusBadge>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ServiceCatalogStatusBadge],
    }).compileComponents();
    fixture = TestBed.createComponent(ServiceCatalogStatusBadge);
  });

  it('renders active state', () => {
    fixture.componentRef.setInput('active', true);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Ativo');
  });

  it('renders inactive state', () => {
    fixture.componentRef.setInput('active', false);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Inativo');
  });
});
