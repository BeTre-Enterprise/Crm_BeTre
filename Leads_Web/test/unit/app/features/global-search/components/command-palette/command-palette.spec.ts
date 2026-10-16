import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import type { GlobalSearchHitDto, GlobalSearchResponseDto } from '@core/api/generated';
import { GlobalSearchService } from '@core/search/global-search.service';

import { CommandPalette, highlight } from '@features/global-search/components/command-palette/command-palette';

function hit(partial: Partial<GlobalSearchHitDto> & { id: string }): GlobalSearchHitDto {
  return {
    entityType: 'Company',
    title: 'ACME',
    subtitle: null,
    actionUrl: `/app/companies/${partial.id}`,
    matches: [],
    score: 100,
    ...partial,
  };
}

function response(items: GlobalSearchHitDto[]): GlobalSearchResponseDto {
  return { items, skippedForPermission: [] };
}

@Component({
  imports: [CommandPalette],
  template: `<app-command-palette [open]="open()" (closed)="open.set(false)" />`,
})
class Host {
  readonly open = signal(true);
}

describe('CommandPalette', () => {
  let fixture: ComponentFixture<Host>;
  let search: { search: ReturnType<typeof vi.fn> };

  function setup(searchImpl?: ReturnType<typeof vi.fn>) {
    search = { search: searchImpl ?? vi.fn().mockReturnValue(of(response([]))) };

    TestBed.configureTestingModule({
      imports: [Host],
      providers: [provideRouter([]), { provide: GlobalSearchService, useValue: search }],
    });

    fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
  }

  function type(text: string): void {
    const input = fixture.nativeElement.querySelector('.palette__input') as HTMLInputElement;
    input.value = text;
    input.dispatchEvent(new Event('input'));


    fixture.detectChanges();
  }

  function press(key: string): void {
    const input = fixture.nativeElement.querySelector('.palette__input') as HTMLInputElement;
    input.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }));
    fixture.detectChanges();
  }

  function options(): HTMLElement[] {
    return Array.from(fixture.nativeElement.querySelectorAll('[role="option"]'));
  }



  function advance(ms: number): void {
    vi.advanceTimersByTime(ms);
    fixture.detectChanges();
  }

  beforeEach(() => vi.useFakeTimers());

  afterEach(() => {
    vi.useRealTimers();
    TestBed.resetTestingModule();
  });

  it('does not ask the API for a term the API would refuse', () => {


    setup();

    type('a');
    advance(300);
    fixture.detectChanges();

    expect(search.search).not.toHaveBeenCalled();
  });

  it('asks once for a burst of typing', () => {
    setup();

    type('ac');
    advance(50);
    type('acm');
    advance(50);
    type('acme');
    advance(300);
    fixture.detectChanges();

    expect(search.search).toHaveBeenCalledTimes(1);
    expect(search.search).toHaveBeenCalledWith('acme', 15);
  });

  it('never paints the answer of a term the person already abandoned', () => {


    const slow = of(response([hit({ id: 'stale', title: 'Resposta velha' })])).pipe();
    const impl = vi
      .fn()
      .mockReturnValueOnce(slow)
      .mockReturnValue(of(response([hit({ id: 'fresh', title: 'Resposta nova' })])));
    setup(impl);

    type('ac');
    advance(230);
    type('acme');
    advance(300);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Resposta nova');
    expect(fixture.nativeElement.textContent).not.toContain('Resposta velha');
  });

  it('walks the results with the arrows and opens with Enter', () => {
    setup(
      vi
        .fn()
        .mockReturnValue(
          of(
            response([
              hit({ id: 'a', title: 'ACME' }),
              hit({ id: 'b', title: 'ACME Serviços' }),
              hit({ id: 'c', entityType: 'Contact', title: 'Ana', actionUrl: '/app/contacts/c' }),
            ]),
          ),
        ),
    );
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    type('ac');
    advance(300);
    fixture.detectChanges();



    expect(options()[0].getAttribute('aria-selected')).toBe('true');

    press('ArrowDown');
    press('ArrowDown');
    expect(options()[2].getAttribute('aria-selected')).toBe('true');

    press('Enter');
    expect(navigate).toHaveBeenCalledWith('/app/contacts/c');
  });

  it('wraps around instead of stopping at the ends', () => {
    setup(
      vi.fn().mockReturnValue(of(response([hit({ id: 'a' }), hit({ id: 'b', title: 'Outra' })]))),
    );

    type('ac');
    advance(300);
    fixture.detectChanges();

    press('ArrowUp');
    expect(options()[1].getAttribute('aria-selected')).toBe('true');
  });

  it('opens where the API says, and not where the screen guesses', () => {


    setup(
      vi.fn().mockReturnValue(
        of(
          response([
            hit({
              id: 'stage-1',
              entityType: 'OpportunityStage',
              title: 'Prospecção',
              actionUrl: '/app/opportunity-stages/stage-1',
            }),
          ]),
        ),
      ),
    );
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    type('pros');
    advance(300);
    fixture.detectChanges();
    press('Enter');

    expect(navigate).toHaveBeenCalledWith('/app/opportunity-stages/stage-1');
  });

  it('groups by type without reordering what the API ranked', () => {
    setup(
      vi
        .fn()
        .mockReturnValue(
          of(
            response([
              hit({ id: 'c1', entityType: 'Contact', title: 'Ana Silva' }),
              hit({ id: 'e1', entityType: 'Company', title: 'Silva ME' }),
              hit({ id: 'c2', entityType: 'Contact', title: 'Bruno Silva' }),
            ]),
          ),
        ),
    );

    type('silva');
    advance(300);
    fixture.detectChanges();

    const labels = Array.from(fixture.nativeElement.querySelectorAll('.palette__group-label')).map(
      (element) => (element as HTMLElement).textContent?.trim(),
    );


    expect(labels).toEqual(['Contatos', 'Empresas']);
    expect(options().map((option) => option.textContent?.trim())).toHaveLength(3);
  });

  it('says a term found nothing instead of showing an empty box', () => {
    setup();

    type('zzzz');
    advance(300);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Nenhum resultado');
  });

  it('says the search failed instead of pretending nothing exists', () => {

    setup(vi.fn().mockReturnValue(throwError(() => new Error('offline'))));

    type('acme');
    advance(300);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Não foi possível buscar');
    expect(fixture.nativeElement.textContent).not.toContain('Nenhum resultado');
  });

  it('tells the person a type was withheld by permission', () => {
    setup(
      vi.fn().mockReturnValue(
        of({
          items: [hit({ id: 'a' })],
          skippedForPermission: ['User'],
        } as GlobalSearchResponseDto),
      ),
    );

    type('ana');
    advance(300);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('seu acesso não os inclui');
    expect(fixture.nativeElement.textContent).toContain('Usuários');
  });

  it('keeps nothing from the previous search when it closes', () => {


    setup(vi.fn().mockReturnValue(of(response([hit({ id: 'a', title: 'Segredo Ltda' })]))));

    type('seg');
    advance(300);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Segredo Ltda');

    fixture.componentInstance.open.set(false);
    fixture.detectChanges();
    fixture.componentInstance.open.set(true);
    fixture.detectChanges();
    advance(300);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Segredo Ltda');
    expect((fixture.nativeElement.querySelector('.palette__input') as HTMLInputElement).value).toBe(
      '',
    );
  });
});

describe('highlight', () => {
  it('marks the stretch that matched', () => {
    expect(highlight('ACME Serviços', 'serv')).toEqual({
      before: 'ACME ',
      match: 'Serv',
      after: 'iços',
    });
  });

  it('keeps the original casing of the text, not of the term', () => {
    expect(highlight('ACME', 'acme')).toEqual({ before: '', match: 'ACME', after: '' });
  });

  it('leaves the title whole when the term matched somewhere else', () => {


    expect(highlight('Projeto BI', 'silva')).toEqual({
      before: 'Projeto BI',
      match: '',
      after: '',
    });
  });

  it('keeps the title readable as one word', () => {


    const parts = highlight('Segredo Ltda', 'seg');
    expect(parts.before + parts.match + parts.after).toBe('Segredo Ltda');
  });
});
