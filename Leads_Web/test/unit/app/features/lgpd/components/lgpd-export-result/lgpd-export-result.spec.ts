import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LgpdExportResult } from '@features/lgpd/components/lgpd-export-result/lgpd-export-result';

describe('LgpdExportResult', () => {
  let fixture: ComponentFixture<LgpdExportResult>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LgpdExportResult],
    }).compileComponents();

    fixture = TestBed.createComponent(LgpdExportResult);
  });

  it('renders found grouped entities', () => {
    fixture.componentRef.setInput('result', {
      emailSearched: 'titular@empresa.com',
      found: true,
      summary: { leads: 1 },
      entities: [
        {
          entityType: 'Lead',
          id: 'lead-1',
          personalFields: { email: 'titular@empresa.com' },
        },
      ],
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Dados encontrados');
    expect(fixture.nativeElement.textContent).toContain('lead-1');
  });

  it('renders not found state', () => {
    fixture.componentRef.setInput('result', {
      emailSearched: 'none@empresa.com',
      found: false,
      entities: [],
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Titular não localizado');
  });
});
