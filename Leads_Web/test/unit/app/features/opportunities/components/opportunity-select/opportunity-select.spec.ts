import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { OpportunitiesService } from '@features/opportunities/services/opportunities.service';
import { OpportunitySelect } from '@features/opportunities/components/opportunity-select/opportunity-select';

describe('OpportunitySelect', () => {
  let fixture: ComponentFixture<OpportunitySelect>;
  let opportunities: {
    search: ReturnType<typeof vi.fn>;
    getByIdSilently: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    opportunities = {
      search: vi.fn().mockReturnValue(of({ items: [] })),
      getByIdSilently: vi
        .fn()
        .mockReturnValue(of({ id: 'opp-1', title: 'Oportunidade selecionada' })),
    };

    await TestBed.configureTestingModule({
      imports: [OpportunitySelect],
      providers: [{ provide: OpportunitiesService, useValue: opportunities }],
    }).compileComponents();

    fixture = TestBed.createComponent(OpportunitySelect);
  });

  it('loads options once during initialization', () => {
    fixture.detectChanges();

    expect(opportunities.search).toHaveBeenCalledTimes(1);
  });

  it('hydrates a missing selected option with the silent lookup', () => {
    fixture.detectChanges();
    fixture.componentInstance.writeValue('opp-1');

    expect(opportunities.getByIdSilently).toHaveBeenCalledWith('opp-1');
  });
});
