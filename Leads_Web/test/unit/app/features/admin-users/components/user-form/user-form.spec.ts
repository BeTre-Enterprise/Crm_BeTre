import { ComponentFixture, TestBed } from '@angular/core/testing';

import { UserForm } from '@features/admin-users/components/user-form/user-form';

describe('UserForm', () => {
  async function setup(createMode = true): Promise<ComponentFixture<UserForm>> {
    await TestBed.configureTestingModule({
      imports: [UserForm],
    }).compileComponents();

    const fixture = TestBed.createComponent(UserForm);
    fixture.componentRef.setInput('createMode', createMode);
    fixture.detectChanges();
    return fixture;
  }

  it('emits an invite payload — name, email and roles, never a password', async () => {
    const fixture = await setup(true);
    const emitted: unknown[] = [];
    const component = fixture.componentInstance as unknown as {
      form: { patchValue: (value: Record<string, unknown>) => void };
      submit: () => void;
      submitted: UserForm['submitted'];
    };
    component.submitted.subscribe((payload) => emitted.push(payload));

    component.form.patchValue({
      name: 'Admin Novo',
      email: 'ADMIN@BETRE.LOCAL',
      confirmEmail: 'admin@betre.local',
      Admin: true,
      Comercial: false,
      Leitura: true,
    });
    component.submit();



    expect(emitted[0]).toEqual({
      name: 'Admin Novo',
      email: 'admin@betre.local',
      roles: ['Admin', 'Leitura'],
    });
    expect(emitted[0]).not.toHaveProperty('password');
  });

  it('emits an update payload with the same shape', async () => {
    const fixture = await setup(false);
    const emitted: unknown[] = [];
    fixture.componentRef.setInput('user', {
      id: 'user-1',
      name: 'Luis',
      email: 'luis@betre.com',
      roles: ['Comercial'],
      isActive: true,
      createdAt: '2026-05-01T00:00:00Z',
    });
    fixture.detectChanges();
    const component = fixture.componentInstance as unknown as {
      submit: () => void;
      submitted: UserForm['submitted'];
    };
    component.submitted.subscribe((payload) => emitted.push(payload));

    component.submit();

    expect(emitted[0]).toEqual({
      name: 'Luis',
      email: 'luis@betre.com',
      roles: ['Comercial'],
    });
  });

  it('never renders a password field, in either mode', async () => {
    for (const createMode of [true, false]) {
      const fixture = await setup(createMode);
      const html = (fixture.nativeElement as HTMLElement).innerHTML;

      expect(html).not.toContain('type="password"');
      TestBed.resetTestingModule();
    }
  });

  it('requires the e-mail to be typed twice when inviting', async () => {


    const fixture = await setup(true);
    const emitted: unknown[] = [];
    const component = fixture.componentInstance as unknown as {
      form: { patchValue: (value: Record<string, unknown>) => void };
      submit: () => void;
      submitted: UserForm['submitted'];
    };
    component.submitted.subscribe((payload) => emitted.push(payload));

    component.form.patchValue({
      name: 'Admin Novo',
      email: 'admin@betre.local',
      confirmEmail: 'admim@betre.local',
      Comercial: true,
    });
    component.submit();

    expect(emitted).toEqual([]);
  });
});
