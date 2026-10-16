import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Home } from '@features/home/home';

describe('Home', () => {
  let fixture: ComponentFixture<Home>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Home],
    }).compileComponents();

    fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
  });

  it('should render the operational placeholder', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.querySelector('h1')?.textContent).toContain('Workspace comercial');
    expect(compiled.querySelector('h1')?.textContent).toContain('pronto para operação');
    expect(compiled.textContent).toContain('Pipeline');
  });
});
