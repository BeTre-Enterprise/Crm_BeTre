import { TestBed } from '@angular/core/testing';

import { UserStatusBadge } from '@features/admin-users/components/user-status-badge/user-status-badge';

describe('UserStatusBadge', () => {
  it('renders active and inactive states', async () => {
    await TestBed.configureTestingModule({ imports: [UserStatusBadge] }).compileComponents();

    const fixture = TestBed.createComponent(UserStatusBadge);
    fixture.componentRef.setInput('active', true);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Ativo');

    fixture.componentRef.setInput('active', false);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Inativo');
  });
});
