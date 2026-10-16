import { Component, computed, effect, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import { OverlayHost } from '@shared/ui/overlay/overlay-host';
import { ActionButton } from '@shared/ui/action-button/action-button';
import { TextField } from '@shared/ui/forms/text-field/text-field';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';

import type {
  ReferenceCatalogDefinition,
  ReferenceCatalogItem,
  ReferenceCatalogUpsert,
} from '../../models/reference-catalog.models';

/**
 * Cadastro e edição de um registro de referência, em drawer.
 *
 * Drawer e não página: o formulário tem três campos e a decisão que o administrador está
 * tomando é sobre a lista — navegar para outra tela e voltar perde o contexto de onde ele
 * estava e por quê.
 *
 * O código só é editável na criação. Depois disso ele é a chave que o histórico e as
 * migrations de classificação usam: renomear o rótulo é seguro, trocar o código não.
 */
@Component({
  selector: 'app-reference-catalog-form',
  imports: [ActionButton, OverlayHost, ReactiveFormsModule, TextField, TextareaField],
  templateUrl: './reference-catalog-form.html',
  styleUrl: './reference-catalog-form.scss',
})
export class ReferenceCatalogForm {
  readonly catalog = input.required<ReferenceCatalogDefinition>();
  readonly editing = input<ReferenceCatalogItem | null>(null);
  readonly saving = input(false);
  readonly fieldError = input<string | null>(null);

  readonly submitted = output<ReferenceCatalogUpsert>();
  readonly cancelled = output<void>();

  protected readonly form = new FormGroup({
    code: new FormControl('', { nonNullable: true }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    description: new FormControl('', { nonNullable: true }),
    sortOrder: new FormControl(0, { nonNullable: true }),
  });

  protected readonly isEdit = computed(() => this.editing() !== null);

  protected readonly heading = computed(() => {
    const { article, singular } = this.catalog();
    const determiner = article === 'a' ? 'Nova' : 'Novo';
    return this.isEdit() ? `Editar ${singular}` : `${determiner} ${singular}`;
  });

  constructor() {
    effect(() => {
      const item = this.editing();
      this.form.reset({
        code: item?.code ?? '',
        name: item?.name ?? '',
        description: item?.description ?? '',
        sortOrder: item?.sortOrder ?? 0,
      });

      if (item) this.form.controls.code.disable();
      else this.form.controls.code.enable();
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const catalog = this.catalog();

    this.submitted.emit({
      code: catalog.hasCode ? value.code.trim() : undefined,
      name: value.name.trim(),
      description: value.description.trim() || null,
      sortOrder: catalog.hasSortOrder ? Number(value.sortOrder) || 0 : undefined,
    });
  }

  protected cancel(): void {
    this.cancelled.emit();
  }
}
