import { ComponentFixture, TestBed } from '@angular/core/testing';

import type { Capability } from '@core/api/generated';
import { AuthService } from '@core/auth/auth.service';
import { authStub } from '@testing/auth-stub';

import { QuickCreateService } from '@features/quick-create/quick-create.service';
import { QuickCreateMenu } from '@features/quick-create/components/quick-create-menu';

describe('QuickCreateMenu', () => {
  let fixture: ComponentFixture<QuickCreateMenu>;
  let quickCreate: QuickCreateService;

  function setup(...capabilities: Capability[]) {
    TestBed.configureTestingModule({
      imports: [QuickCreateMenu],
      providers: [{ provide: AuthService, useValue: authStub({ capabilities }) }],
    });

    fixture = TestBed.createComponent(QuickCreateMenu);
    fixture.detectChanges();
    quickCreate = TestBed.inject(QuickCreateService);
  }

  function buttons(): HTMLButtonElement[] {
    return Array.from(fixture.nativeElement.querySelectorAll('button'));
  }

  afterEach(() => TestBed.resetTestingModule());

  it('offers only what this session can create', () => {


    setup('companies.write', 'contacts.write');

    (fixture.nativeElement.querySelector('.quick-menu__trigger') as HTMLButtonElement).click();
    fixture.detectChanges();

    const labels = buttons()
      .filter((button) => button.classList.contains('quick-menu__item'))
      .map((button) => button.textContent?.trim());

    expect(labels).toEqual(['Empresa', 'Contato']);
  });

  it('goes straight to the only thing the session can create', () => {

    setup('activities.write');

    const trigger = fixture.nativeElement.querySelector(
      '.quick-menu__trigger',
    ) as HTMLButtonElement;

    expect(trigger.textContent).toContain('Criar atividade');

    trigger.click();
    fixture.detectChanges();

    expect(quickCreate.current()).toEqual({ kind: 'activity', context: {} });
  });

  it('does not exist for a session that cannot create anything', () => {
    setup('leads.read');

    expect(fixture.nativeElement.querySelector('.quick-menu')).toBeNull();
  });

  it('opens the drawer for the chosen kind', () => {
    setup('companies.write', 'opportunities.write');

    (fixture.nativeElement.querySelector('.quick-menu__trigger') as HTMLButtonElement).click();
    fixture.detectChanges();

    const opportunity = buttons().find((button) => button.textContent?.trim() === 'Oportunidade');
    opportunity?.click();
    fixture.detectChanges();

    expect(quickCreate.current()?.kind).toBe('opportunity');


    expect(fixture.nativeElement.querySelector('.quick-menu__list')).toBeNull();
  });
});
