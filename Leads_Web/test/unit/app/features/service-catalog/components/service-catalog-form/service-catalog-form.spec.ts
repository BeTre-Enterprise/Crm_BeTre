import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ServiceCatalogForm } from '@features/service-catalog/components/service-catalog-form/service-catalog-form';

describe('ServiceCatalogForm', () => {
  let fixture: ComponentFixture<ServiceCatalogForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ServiceCatalogForm] }).compileComponents();
    fixture = TestBed.createComponent(ServiceCatalogForm);
    fixture.detectChanges();
  });

  it('emits normalized payload on submit', () => {
    const spy = vi.spyOn(fixture.componentInstance.submitted, 'emit');
    const form = fixture.componentInstance['form'];
    form.patchValue({
      code: ' dev-api ',
      name: ' API Squad ',
      category: 'Software',
      defaultUnit: 'Hour',
      description: ' Desenvolvimento ',
      tags: ' api ',
    });

    fixture.componentInstance['submit']();

    expect(spy).toHaveBeenCalledWith({
      code: 'DEV-API',
      name: 'API Squad',
      category: 'Software',
      defaultUnit: 'Hour',
      description: 'Desenvolvimento',
      tags: 'api',
    });
  });

  it('patches existing item', () => {
    fixture.componentRef.setInput('item', {
      code: 'BI-DASH',
      name: 'Dashboard BI',
      category: 'DataBI',
      defaultUnit: 'Fixed',
      description: 'Power BI',
      tags: 'bi',
    });
    fixture.detectChanges();

    expect(fixture.componentInstance['form'].getRawValue()).toEqual(
      expect.objectContaining({ code: 'BI-DASH', category: 'DataBI', defaultUnit: 'Fixed' }),
    );
  });
});
