import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { vi } from 'vitest';

import {
  REFERENCE_CATALOGS,
  type ReferenceCatalogDefinition,
} from '@features/admin-reference-catalogs/models/reference-catalog.models';
import { ReferenceCatalogForm } from '@features/admin-reference-catalogs/components/reference-catalog-form/reference-catalog-form';

function catalog(slug: string): ReferenceCatalogDefinition {
  return REFERENCE_CATALOGS.find((entry) => entry.slug === slug)!;
}

async function setup(
  slug: string,
  editing: Record<string, unknown> | null = null,
): Promise<ComponentFixture<ReferenceCatalogForm>> {
  await TestBed.configureTestingModule({ imports: [ReferenceCatalogForm] }).compileComponents();

  const fixture = TestBed.createComponent(ReferenceCatalogForm);
  fixture.componentRef.setInput('catalog', catalog(slug));
  fixture.componentRef.setInput('editing', editing);
  fixture.detectChanges();
  return fixture;
}

describe('ReferenceCatalogForm', () => {
  it('refuses to submit without a name', async () => {
    const fixture = await setup('commercial-sources');
    const submitted = vi.fn();
    fixture.componentInstance.submitted.subscribe(submitted);

    (fixture.componentInstance as unknown as { submit(): void }).submit();

    expect(submitted).not.toHaveBeenCalled();
  });

  it('sends code and order for a catalog that has them', async () => {
    const fixture = await setup('commercial-sources');
    const submitted = vi.fn();
    fixture.componentInstance.submitted.subscribe(submitted);

    const form = (fixture.componentInstance as unknown as { form: { setValue(v: unknown): void } })
      .form;
    form.setValue({ code: ' Feira Tech ', name: '  Feira Tech  ', description: '  ', sortOrder: 40 });
    (fixture.componentInstance as unknown as { submit(): void }).submit();



    expect(submitted).toHaveBeenCalledWith({
      code: 'Feira Tech',
      name: 'Feira Tech',
      description: null,
      sortOrder: 40,
    });
  });

  it('omits code and order for a catalog that has neither', async () => {


    const fixture = await setup('opportunity-categories');
    const submitted = vi.fn();
    fixture.componentInstance.submitted.subscribe(submitted);

    const form = (fixture.componentInstance as unknown as { form: { setValue(v: unknown): void } })
      .form;
    form.setValue({ code: '', name: 'Aplicativo', description: 'Projeto de app', sortOrder: 0 });
    (fixture.componentInstance as unknown as { submit(): void }).submit();

    expect(submitted).toHaveBeenCalledWith({
      code: undefined,
      name: 'Aplicativo',
      description: 'Projeto de app',
      sortOrder: undefined,
    });
  });

  it('locks the code while editing', async () => {


    const fixture = await setup('commercial-sources', {
      id: 'source-1',
      code: 'indicacao',
      name: 'Indicação',
      isActive: true,
    });

    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      '#catalog-code',
    );

    expect(input?.readOnly).toBe(true);
    expect(input?.value).toBe('indicacao');
  });

  it('leaves the code editable while creating', async () => {
    const fixture = await setup('commercial-sources');

    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      '#catalog-code',
    );

    expect(input?.readOnly).toBe(false);
  });
});
