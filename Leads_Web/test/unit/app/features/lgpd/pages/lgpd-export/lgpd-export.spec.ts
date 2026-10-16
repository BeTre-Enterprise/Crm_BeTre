import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { LgpdService } from '@features/lgpd/services/lgpd.service';
import { LgpdExportPage } from '@features/lgpd/pages/lgpd-export/lgpd-export';

describe('LgpdExportPage', () => {
  let service: { exportByEmail: ReturnType<typeof vi.fn> };

  async function setup(found = true): Promise<ComponentFixture<LgpdExportPage>> {
    TestBed.resetTestingModule();
    service = {
      exportByEmail: vi.fn().mockReturnValue(
        of({
          emailSearched: 'titular@empresa.com',
          found,
          summary: { leads: found ? 1 : 0 },
          entities: found
            ? [
                {
                  entityType: 'Lead',
                  id: 'lead-1',
                  personalFields: { email: 'titular@empresa.com' },
                },
              ]
            : [],
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [LgpdExportPage],
      providers: [provideRouter([]), { provide: LgpdService, useValue: service }],
    }).compileComponents();

    const fixture = TestBed.createComponent(LgpdExportPage);
    fixture.detectChanges();
    return fixture;
  }

  it('exports and renders found data', async () => {
    const fixture = await setup(true);

    fixture.componentInstance['export']('titular@empresa.com');
    fixture.detectChanges();

    expect(service.exportByEmail).toHaveBeenCalledWith('titular@empresa.com');
    expect(fixture.nativeElement.textContent).toContain('Dados encontrados');
    expect(fixture.nativeElement.textContent).toContain('lead-1');
  });

  it('renders not found result', async () => {
    const fixture = await setup(false);

    fixture.componentInstance['export']('none@empresa.com');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Titular não localizado');
  });

  it('shows api error', async () => {
    const fixture = await setup();
    service.exportByEmail.mockReturnValueOnce(throwError(() => new Error('api')));

    fixture.componentInstance['export']('fail@empresa.com');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Não foi possível exportar');
  });
});
