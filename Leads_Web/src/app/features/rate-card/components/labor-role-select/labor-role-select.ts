import {
  Component,
  EventEmitter,
  Input,
  OnInit,
  Output,
  computed,
  inject,
  signal,
} from '@angular/core';

import { FormField } from '@shared/ui/forms/form-field/form-field';
import { Listbox } from '@shared/ui/forms/listbox/listbox';
import type { SelectOption } from '@shared/ui/forms/select-option';
import { catchError, of } from 'rxjs';

import type { LaborRoleDto } from '../../models/rate-card.models';
import { RateCardService } from '../../services/rate-card.service';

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
  selector: 'app-labor-role-select',
  imports: [FormField, Listbox],
  templateUrl: './labor-role-select.html',
  styleUrl: './labor-role-select.scss',
})
export class LaborRoleSelect implements OnInit {
  private readonly rateCard = inject(RateCardService);

  @Input() id = 'labor-role-select';
  @Input() value = '';
  @Input() label = 'Papel';
  @Input() includeInactive = false;
  @Input() allowEmpty = true;
  @Input() emptyLabel = 'Selecione um papel';
  @Input() disabled = false;

  @Output() readonly valueChange = new EventEmitter<string>();

  protected readonly roles = signal<readonly LaborRoleDto[]>([]);
  protected readonly loading = signal(false);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => {
    const head: SelectOption[] = this.allowEmpty
      ? [{ value: '', label: this.loading() ? 'Carregando papeis...' : this.emptyLabel }]
      : [];
    return [
      ...head,
      ...this.roles().map((role) => ({
        value: role.id,
        label: `${role.name}${role.level ? ` - ${role.level}` : ''}`,
        description: role.isActive ? undefined : 'inativo',
      })),
    ];
  });

  ngOnInit(): void {
    this.loading.set(true);
    this.rateCard
      .searchLaborRoles({
        page: 1,
        pageSize: 100,
        isActive: this.includeInactive ? null : true,
        sortBy: 'name',
        sortDir: 'asc',
      })
      .pipe(catchError(() => of({ items: [], total: 0 })))
      .subscribe((result) => {
        this.roles.set(result.items ?? []);
        this.loading.set(false);
      });
  }

  protected changed(value: string): void {
    this.value = value;
    this.valueChange.emit(value);
  }
}
