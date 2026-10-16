import { Component, forwardRef, inject, Input, OnInit, signal, computed } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { catchError, of, take } from 'rxjs';

import type { OpportunityStageDto } from '../../models/opportunity-stages.models';
import { AdminOpportunityStagesService } from '../../services/admin-opportunity-stages.service';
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
  selector: 'app-admin-opportunity-stage-select',
  imports: [FormField, Listbox],
  templateUrl: './opportunity-stage-select.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => OpportunityStageSelect),
      multi: true,
    },
  ],
})
export class OpportunityStageSelect implements ControlValueAccessor, OnInit {
  private readonly stagesService = inject(AdminOpportunityStagesService);

  @Input() id = 'admin-opportunity-stage-select';
  @Input() label = 'Etapa';
  @Input() emptyLabel = 'Selecione uma etapa';
  @Input() activeOnly = true;

  protected readonly options = signal<readonly OpportunityStageDto[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.loading() ? 'Carregando etapas...' : this.emptyLabel },
    ...this.options().map((stage) => ({
      value: stage.id,
      label: `${stage.sortOrder} - ${stage.name}`,
    })),
  ]);
  protected readonly loading = signal(true);
  protected value = '';
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.stagesService
      .list()
      .pipe(
        catchError(() => of([])),
        take(1),
      )
      .subscribe((stages) => {
        this.options.set(this.activeOnly ? stages.filter((stage) => stage.isActive) : stages);
        this.loading.set(false);
      });
  }

  writeValue(value: string | null): void {
    this.value = value ?? '';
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
    this.value = value;
    this.onChange(value);
  }

  protected blur(): void {
    this.onTouched();
  }
}
