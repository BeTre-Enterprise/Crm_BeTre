import { TestBed } from '@angular/core/testing';

import { QUICK_CREATE_CAPABILITY, QuickCreateService } from '@features/quick-create/quick-create.service';

describe('QuickCreateService', () => {
  let service: QuickCreateService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(QuickCreateService);
  });

  it('starts closed', () => {
    expect(service.isOpen()).toBe(false);
    expect(service.current()).toBeNull();
  });

  it('carries what the origin screen already knows', () => {

    service.open('contact', { companyId: 'company-1', companyName: 'ONIUM' });

    expect(service.current()).toEqual({
      kind: 'contact',
      context: { companyId: 'company-1', companyName: 'ONIUM' },
    });
  });

  it('forgets the context when it closes', () => {


    service.open('contact', { companyId: 'company-1' });
    service.close();

    expect(service.current()).toBeNull();

    service.open('contact');
    expect(service.current()?.context).toEqual({});
  });

  it('asks for the same capability the full page asks for', () => {


    expect(QUICK_CREATE_CAPABILITY).toEqual({
      company: 'companies.write',
      contact: 'contacts.write',
      activity: 'activities.write',
      opportunity: 'opportunities.write',
    });
  });
});
