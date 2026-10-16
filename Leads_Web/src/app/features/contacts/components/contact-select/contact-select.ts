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

import { ContactsService } from '../../services/contacts.service';
import type { ContactDto } from '../../models/contacts.models';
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
  selector: 'app-contact-select',
  imports: [FormField, Listbox],
  templateUrl: './contact-select.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => ContactSelect),
      multi: true,
    },
  ],
})
export class ContactSelect implements ControlValueAccessor, OnInit, OnChanges {
  private readonly contacts = inject(ContactsService);

  @Input() id = 'contact-select';
  @Input() label = 'Contato';
  @Input() emptyLabel = 'Selecione um contato';
  @Input() companyId: string | null = null;

  protected readonly options = signal<readonly ContactDto[]>([]);

  protected readonly listboxOptions = computed<readonly SelectOption[]>(() => [
    { value: '', label: this.loading() ? 'Carregando contatos...' : this.emptyLabel },
    ...this.options().map((contact) => ({
      value: contact.id ?? '',
      label: contact.name ?? '',
      description: contact.email || undefined,
    })),
  ]);
  protected readonly loading = signal(true);
  protected readonly value = signal('');
  protected disabled = false;

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngOnInit(): void {
    this.load();
  }

  ngOnChanges(): void {
    this.load();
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
    this.contacts
      .search({
        page: 1,
        pageSize: 100,
        companyId: this.companyId || null,
        sortBy: 'name',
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

    this.contacts
      .getById(value)
      .pipe(take(1))
      .subscribe({
        next: (contact) => this.options.update((items) => [contact, ...items]),
        error: () => undefined,
      });
  }
}
