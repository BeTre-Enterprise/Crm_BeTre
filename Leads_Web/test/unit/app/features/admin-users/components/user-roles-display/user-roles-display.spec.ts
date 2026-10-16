import { TestBed } from '@angular/core/testing';

import { UserRolesDisplay } from '@features/admin-users/components/user-roles-display/user-roles-display';

describe('UserRolesDisplay', () => {
  it('renders roles', async () => {
    await TestBed.configureTestingModule({ imports: [UserRolesDisplay] }).compileComponents();

    const fixture = TestBed.createComponent(UserRolesDisplay);
    fixture.componentRef.setInput('roles', ['Admin', 'Leitura']);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Admin');
    expect(fixture.nativeElement.textContent).toContain('Leitura');
  });
});
