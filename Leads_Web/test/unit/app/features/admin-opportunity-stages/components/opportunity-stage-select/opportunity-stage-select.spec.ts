import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { vi } from 'vitest';

import { AdminOpportunityStagesService } from '@features/admin-opportunity-stages/services/admin-opportunity-stages.service';
import { OpportunityStageSelect } from '@features/admin-opportunity-stages/components/opportunity-stage-select/opportunity-stage-select';

describe('OpportunityStageSelect', () => {
  let fixture: ComponentFixture<OpportunityStageSelect>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [OpportunityStageSelect],
      providers: [
        {
          provide: AdminOpportunityStagesService,
          useValue: {
            list: vi.fn().mockReturnValue(
              of([
                {
                  id: 'stage-1',
                  name: 'Diagnostico',
                  sortOrder: 1,
                  isActive: true,
                  createdAt: '2026-05-01T00:00:00Z',
                },
                {
                  id: 'stage-2',
                  name: 'Arquivado',
                  sortOrder: 2,
                  isActive: false,
                  createdAt: '2026-05-01T00:00:00Z',
                },
              ]),
            ),
          },
        },
      ],
    });

    fixture = TestBed.createComponent(OpportunityStageSelect);
    fixture.detectChanges();
  });

  it('should render active stage options by default', () => {
    (fixture.nativeElement.querySelector('.listbox__trigger') as HTMLButtonElement).click();
    fixture.detectChanges();

    const options = Array.from(fixture.nativeElement.querySelectorAll('[role="option"]')).map(
      (option) => (option as HTMLElement).textContent ?? '',
    );

    expect(options.join(' ')).toContain('Diagnostico');
    expect(options.join(' ')).not.toContain('Arquivado');
  });
});
