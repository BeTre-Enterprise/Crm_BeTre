import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { DescriptionItem } from '@shared/ui/description-list/description-item';
import { DescriptionList } from '@shared/ui/description-list/description-list';

@Component({
  imports: [DescriptionList, DescriptionItem],
  template: `
    <app-description-list>
      <app-description-item label="Criado em">29/08/2026</app-description-item>
      <app-description-item label="Status"><span class="selo">Ativo</span></app-description-item>
    </app-description-list>
  `,
})
class Host {}

describe('DescriptionList', () => {



  it('usa marcação de lista de definição, não dois textos soltos', async () => {
    await TestBed.configureTestingModule({ imports: [Host] }).compileComponents();
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    expect(host.querySelector('dl')).not.toBeNull();

    const terms = [...host.querySelectorAll('dt')].map((dt) => dt.textContent?.trim());
    const values = [...host.querySelectorAll('dd')].map((dd) => dd.textContent?.trim());

    expect(terms).toEqual(['Criado em', 'Status']);
    expect(values).toEqual(['29/08/2026', 'Ativo']);
  });

  it('o valor comporta um componente, não só texto', async () => {
    await TestBed.configureTestingModule({ imports: [Host] }).compileComponents();
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('dd .selo')).not.toBeNull();
  });
});
