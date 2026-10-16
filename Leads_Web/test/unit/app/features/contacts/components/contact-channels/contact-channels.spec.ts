import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ContactChannels } from '@features/contacts/components/contact-channels/contact-channels';

describe('ContactChannels', () => {
  let fixture: ComponentFixture<ContactChannels>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ContactChannels] }).compileComponents();
    fixture = TestBed.createComponent(ContactChannels);
  });

  function element(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  it('should show the value next to the action, not only the action', () => {
    fixture.componentRef.setInput('email', 'maria@cliente.com');
    fixture.componentRef.setInput('phone', '(11) 99999-0000');
    fixture.componentRef.setInput('whatsApp', '(11) 98888-0000');
    fixture.detectChanges();

    expect(element().textContent).toContain('maria@cliente.com');
    expect(element().textContent).toContain('(11) 99999-0000');
    expect(element().querySelector('a[href="mailto:maria@cliente.com"]')).not.toBeNull();
    expect(element().querySelector('a[href="tel:11999990000"]')).not.toBeNull();
    expect(element().querySelector('a[href="https://wa.me/11988880000"]')).not.toBeNull();
  });

  it('should fall back to the phone number when there is no dedicated WhatsApp', () => {
    fixture.componentRef.setInput('phone', '11 97777-0000');
    fixture.detectChanges();

    expect(element().querySelector('a[href="https://wa.me/11977770000"]')).not.toBeNull();
  });

  it('should say the contact is not reachable when no channel exists', () => {
    fixture.detectChanges();

    expect(element().querySelectorAll('a').length).toBe(0);
    expect(element().textContent).toContain('Sem canal cadastrado');
  });
});
