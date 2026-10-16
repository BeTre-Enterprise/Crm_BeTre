import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LaborRoleForm } from '@features/rate-card/components/labor-role-form/labor-role-form';

describe('LaborRoleForm', () => {
  let fixture: ComponentFixture<LaborRoleForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [LaborRoleForm] }).compileComponents();
    fixture = TestBed.createComponent(LaborRoleForm);
    fixture.detectChanges();
  });

  it('emits normalized payload on submit', () => {
    const spy = vi.spyOn(fixture.componentInstance.submitted, 'emit');
    fixture.componentInstance['form'].patchValue({
      name: ' Dev .NET Sênior ',
      level: ' Sênior ',
      description: ' Lidera squad ',
    });

    fixture.componentInstance['submit']();

    expect(spy).toHaveBeenCalledWith({
      name: 'Dev .NET Sênior',
      level: 'Sênior',
      description: 'Lidera squad',
    });
  });

  it('patches existing role', () => {
    fixture.componentRef.setInput('role', {
      id: 'role-1',
      name: 'Designer',
      level: 'Pleno',
      description: 'UX/UI',
      isActive: true,
      createdAt: '2026-01-01T00:00:00Z',
    });
    fixture.detectChanges();

    expect(fixture.componentInstance['form'].getRawValue()).toEqual(
      expect.objectContaining({ name: 'Designer', level: 'Pleno' }),
    );
  });

  it('normalizes legacy seniority values', () => {
    fixture.componentRef.setInput('role', {
      id: 'role-1',
      name: 'Dev',
      level: 'Senior',
      isActive: true,
      createdAt: '2026-01-01T00:00:00Z',
    });
    fixture.detectChanges();

    expect(fixture.componentInstance['form'].getRawValue()).toEqual(
      expect.objectContaining({ level: 'Sênior' }),
    );
  });
});
