import {
  Component,
  forwardRef,
  inject,
  Input,
  OnChanges,
  OnInit,
  signal,
  computed,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { take } from 'rxjs';

import type { OpportunityDto } from '../../models/opportunities.models';
import { OpportunitiesService } from '../../services/opportunities.service';
import { FormField } from '@shared/ui/forms/form-field/form-field';
import type { SelectOption } from '@shared/ui/forms/select-option';
import { Listbox } from '@shared/ui/forms/listbox/listbox';

@Component({
  /*
   * O `id` pertence ao CONTROLE, nao ao elemento do componente.
   *
   * As telas escrevem `<app-...-select id="convert-stage-id">`, o Angular deixa esse atributo no
   * host, e o componente repassa o mesmo id ao gatilho do Listbox la dentro: dois elementos com
   * o mesmo id no documento. Isso quebra `label[for]` (o rotulo pode apontar para a caixa
   * externa, que nao e focavel), quebra `aria-describedby` e, na pratica, ja quebrou o E2E, que
   * encontrou dois elementos para um seletor de id.
   *
   * Zerar o atributo no host resolve na raiz e mantem a API das telas intacta.
   */
  host: { '[attr.id]': 'null' },
  selector: 'app-opportunity-select',
  imports: [FormField, Listbox],
  templateUrl: './opportunity-select.html',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => OpportunitySelect), multi: true },
  ],
})
export class OpportunitySelect implements ControlValueAccessor, OnInit, OnChanges {
  private readonly opportunities = inject(OpportunitiesService);

  @Input() id = 'opportunity-select';
  @Input() label = 'Oportunidade';
  @Input() emptyLabel = 'Selecione uma oportunidade';
  /**
   * Mensagem de erro do campo. Repassada ao `app-form-field`, que ja sabe ligar `aria-describedby`
   * e reservar a linha de feedback. Antes disto os formularios de estimativa e proposta
   * renderizavam um `<p>` proprio abaixo do seletor: sem cor de perigo (a classe usada nunca
   * existiu), sem associacao com o controle e fora do primitive.
   */
  @Input() error: string | null = null;
  @Input() companyId: string | null = null;
  @Input() contactId: string | null = null;

  protected readonly options = signal<readonly OpportunityDto[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.loading() ? 'Carregando oportunidades...' : this.emptyLabel },
    ...this.options().map((opportunity) => ({
      value: opportunity.id ?? '',
      label: opportunity.title ?? '',
      description: opportunity.companyName || undefined,
    })),
  ]);
  protected readonly loading = signal(true);
  protected readonly value = signal('');
  protected disabled = false;
  private initialized = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.initialized = true;
    this.load();
  }
  ngOnChanges(): void {
    if (this.initialized) {
      this.load();
    }
  }
  writeValue(value: string | null): void {
    this.value.set(value ?? '');
    this.ensureSelectedOption();
  }
  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }
  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }
  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }
  protected change(value: string): void {
    this.value.set(value);
    this.onChange(value);
  }
  protected blur(): void {
    this.onTouched();
  }

  private load(): void {
    this.loading.set(true);
    this.opportunities
      .search({
        page: 1,
        pageSize: 100,
        companyId: this.companyId || null,
        primaryContactId: this.contactId || null,
        status: 'Open',
        sortBy: 'title',
        sortDir: 'asc',
      })
      .pipe(take(1))
      .subscribe((page) => {
        this.options.set(page.items ?? []);
        this.loading.set(false);
        this.ensureSelectedOption();
      });
  }

  private ensureSelectedOption(): void {
    const value = this.value();
    if (!value || this.loading() || this.options().some((item) => item.id === value)) {
      return;
    }

    this.opportunities
      .getByIdSilently(value)
      .pipe(take(1))
      .subscribe({
        next: (opportunity) => this.options.update((items) => [opportunity, ...items]),
        error: () => undefined,
      });
  }
}
