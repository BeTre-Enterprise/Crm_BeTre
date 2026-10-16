import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';

import type { DuplicateCandidateDto, LeadAdminDetails } from '@core/api/generated';
import { CompaniesService } from '@features/companies/services/companies.service';
import { ContactsService } from '@features/contacts/services/contacts.service';
import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { UsersLookupService } from '@core/users/users-lookup.service';

import { LeadsService } from '@features/leads/services/leads.service';
import { LeadConversionWizard } from '@features/leads/components/lead-conversion-wizard/lead-conversion-wizard';

const LEAD: LeadAdminDetails = {
  id: 'lead-1',
  name: 'Maria Cliente',
  email: 'maria@cliente.com',
  company: 'Cliente SA',
  service: 'BI',
  status: 'Created',
  createdAt: '2026-05-06T12:00:00Z',
} as LeadAdminDetails;

function candidate(overrides: Partial<DuplicateCandidateDto> = {}): DuplicateCandidateDto {
  return {
    id: 'company-9',
    entityType: 'Company',
    displayName: 'Cliente S.A.',
    matchReasons: ['cnpj'],
    createdAt: '2026-01-01T00:00:00Z',
    confidence: 'Exact',
    recommendedAction: 'Block',
    ...overrides,
  };
}

describe('LeadConversionWizard', () => {
  async function setup(
    overrides: {
      companies?: readonly DuplicateCandidateDto[];
      contacts?: readonly DuplicateCandidateDto[];
      convert?: ReturnType<typeof vi.fn>;
    } = {},
  ): Promise<{
    fixture: ComponentFixture<LeadConversionWizard>;
    leads: { convert: ReturnType<typeof vi.fn>; conversionSuggestions: ReturnType<typeof vi.fn> };
  }> {
    const leads = {
      conversionSuggestions: vi.fn().mockReturnValue(
        of({
          leadId: 'lead-1',
          companies: overrides.companies ?? [],
          contacts: overrides.contacts ?? [],
        }),
      ),
      convert:
        overrides.convert ??
        vi.fn().mockReturnValue(
          of({
            leadId: 'lead-1',
            companyId: 'company-1',
            contactId: 'contact-1',
            opportunityId: 'opportunity-1',
            companyCreated: true,
            contactCreated: true,
            convertedAt: '2026-05-06T12:00:00Z',
            status: 'Processed',
          }),
        ),
    };

    await TestBed.configureTestingModule({
      imports: [LeadConversionWizard],
      providers: [
        provideRouter([]),
        { provide: LeadsService, useValue: leads },
        {
          provide: CompaniesService,
          useValue: { search: () => of({ items: [{ id: 'company-9', name: 'Cliente S.A.' }] }) },
        },
        {
          provide: ContactsService,
          useValue: { search: () => of({ items: [] }) },
        },
        {
          provide: OpportunitiesService,
          useValue: { stages: () => of([]), categories: () => of([]) },
        },
        { provide: UsersLookupService, useValue: { getOwnerOptions: () => of([]) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(LeadConversionWizard);
    fixture.componentRef.setInput('open', true);
    fixture.componentRef.setInput('lead', LEAD);
    fixture.componentInstance.start(LEAD);
    fixture.detectChanges();

    return { fixture, leads };
  }

  function form(fixture: ComponentFixture<LeadConversionWizard>) {
    return fixture.componentInstance['form'];
  }

  function step(fixture: ComponentFixture<LeadConversionWizard>): string {
    return fixture.componentInstance['step']();
  }

  function advance(fixture: ComponentFixture<LeadConversionWizard>): void {
    (fixture.componentInstance as unknown as { next(): void }).next();
    fixture.detectChanges();
  }

  it('chega preenchido com o que o lead já sabe', async () => {
    const { fixture } = await setup();

    expect(form(fixture).controls.companyName.value).toBe('Cliente SA');
    expect(form(fixture).controls.contactName.value).toBe('Maria Cliente');
    expect(form(fixture).controls.contactEmail.value).toBe('maria@cliente.com');
    expect(form(fixture).controls.opportunityTitle.value).toBe('BI - Cliente SA');
  });



  it('bloqueia criar empresa quando a identidade é forte e já vincula à existente', async () => {
    const { fixture } = await setup({ companies: [candidate()] });

    expect(fixture.componentInstance['companyBlocked']()).toBe(true);
    expect(form(fixture).controls.companyChoice.value).toBe('link');
    expect(form(fixture).controls.companyId.value).toBe('company-9');


    (fixture.componentInstance as unknown as { chooseCompany(c: string): void }).chooseCompany(
      'create',
    );
    fixture.detectChanges();

    expect(
      (fixture.componentInstance as unknown as { blockingReason(): string }).blockingReason(),
    ).toContain('já existe');
  });



  it('deixa criar apesar de uma sugestão fraca', async () => {
    const { fixture } = await setup({
      companies: [candidate({ confidence: 'Medium', recommendedAction: 'Review' })],
    });

    expect(fixture.componentInstance['companyBlocked']()).toBe(false);
    expect(
      (fixture.componentInstance as unknown as { blockingReason(): string }).blockingReason(),
    ).toBe('');
  });

  it('exige escolher a empresa quando a opção é vincular', async () => {
    const { fixture } = await setup();

    (fixture.componentInstance as unknown as { chooseCompany(c: string): void }).chooseCompany(
      'link',
    );
    fixture.detectChanges();

    expect(
      (fixture.componentInstance as unknown as { blockingReason(): string }).blockingReason(),
    ).toContain('Escolha a empresa');
  });


  it('pula o passo de oportunidade quando não haverá oportunidade', async () => {
    const { fixture } = await setup();

    form(fixture).controls.createOpportunity.setValue(false);
    advance(fixture);
    expect(step(fixture)).toBe('contact');
    advance(fixture);
    expect(step(fixture)).toBe('review');

    (fixture.componentInstance as unknown as { previous(): void }).previous();
    expect(step(fixture)).toBe('contact');
  });

  it('não perde o que foi preenchido ao voltar', async () => {
    const { fixture } = await setup();

    advance(fixture);
    form(fixture).controls.contactName.setValue('Maria Editada');
    advance(fixture);
    (fixture.componentInstance as unknown as { previous(): void }).previous();
    fixture.detectChanges();

    expect(form(fixture).controls.contactName.value).toBe('Maria Editada');
    expect(form(fixture).controls.companyName.value).toBe('Cliente SA');
  });

  it('mostra na revisão o que será criado e o que será vinculado', async () => {
    const { fixture } = await setup();

    form(fixture).controls.createOpportunity.setValue(false);
    advance(fixture);
    advance(fixture);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Criar "Cliente SA"');
    expect(text).toContain('Criar "Maria Cliente"');
    expect(text).toContain('Não criar');
  });

  it('converte sem oportunidade quando a caixa está desmarcada', async () => {
    const { fixture, leads } = await setup();

    form(fixture).controls.createOpportunity.setValue(false);
    advance(fixture);
    advance(fixture);
    (fixture.componentInstance as unknown as { submit(): void }).submit();

    expect(leads.convert).toHaveBeenCalledWith(
      'lead-1',
      expect.objectContaining({ createOpportunity: false, opportunity: null }),
    );
  });

  it('converte criando empresa, contato e oportunidade', async () => {
    const { fixture, leads } = await setup();

    advance(fixture);
    advance(fixture);
    advance(fixture);
    (fixture.componentInstance as unknown as { submit(): void }).submit();

    expect(leads.convert).toHaveBeenCalledWith(
      'lead-1',
      expect.objectContaining({
        company: { companyId: null, name: 'Cliente SA' },
        createOpportunity: true,
        opportunity: expect.objectContaining({ title: 'BI - Cliente SA' }),
      }),
    );
  });

  it('oferece atalhos para os registros que acabaram de nascer', async () => {
    const { fixture } = await setup();

    advance(fixture);
    advance(fixture);
    advance(fixture);
    (fixture.componentInstance as unknown as { submit(): void }).submit();
    fixture.detectChanges();

    const links = [...fixture.nativeElement.querySelectorAll('a')].map((a: HTMLAnchorElement) =>
      a.getAttribute('href'),
    );

    expect(links).toContain('/app/companies/company-1');
    expect(links).toContain('/app/contacts/contact-1');
    expect(links).toContain('/app/opportunities/opportunity-1');
  });



  it('erro não deixa a tela parecendo conversão parcial', async () => {
    const { fixture } = await setup({
      convert: vi.fn().mockReturnValue(throwError(() => ({ error: {} }))),
    });

    advance(fixture);
    advance(fixture);
    advance(fixture);
    (fixture.componentInstance as unknown as { submit(): void }).submit();
    fixture.detectChanges();

    expect(fixture.componentInstance['result']()).toBeNull();
    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain(
      'Nenhum registro foi criado',
    );
    expect(fixture.nativeElement.textContent).not.toContain('Conversão concluída');
  });
});
