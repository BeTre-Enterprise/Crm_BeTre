import {
  Component,
  DestroyRef,
  Input,
  OnChanges,
  SimpleChanges,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, finalize, of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';
import { EmptyState } from '@shared/ui/states/empty-state';
import { ErrorState } from '@shared/ui/states/error-state';
import { LoadingState } from '@shared/ui/states/loading-state';
import { DateTimePipe } from '@shared/pipes/date-time.pipe';

import type { EntityContext, EntityNote } from '../../models/entity-context.model';
import { EntityNotesService } from '../../services/entity-notes.service';
import { TextareaField } from '@shared/ui/forms/textarea-field/textarea-field';

@Component({
  selector: 'app-entity-notes-panel',
  imports: [DateTimePipe, EmptyState, ErrorState, LoadingState, ReactiveFormsModule, TextareaField],
  templateUrl: './entity-notes-panel.html',
  styleUrl: './entity-notes-panel.scss',
})
export class EntityNotesPanel implements OnChanges {
  @Input({ required: true }) context!: EntityContext;

  private readonly notes = inject(EntityNotesService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly items = signal<readonly EntityNote[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly noteText = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.minLength(3)],
  });

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['context'] && this.context?.entityId) {
      this.load();
    }
  }

  protected createNote(): void {
    if (!this.auth.can('notes.write')) return;

    if (this.noteText.invalid) {
      this.noteText.markAsTouched();
      return;
    }

    this.saving.set(true);
    this.notes
      .create(this.context, this.noteText.value.trim())
      .pipe(
        catchError(() => {
          this.toasts.error('Não foi possível criar a nota', 'Revise o texto e tente novamente.');
          return of(null);
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((note) => {
        if (!note) return;
        this.items.set([note, ...this.items()]);
        this.noteText.reset('');
        this.toasts.success('Nota criada', 'Contexto interno registrado.');
        this.load(true);
      });
  }

  private load(keepExisting = false): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.notes
      .list(this.context)
      .pipe(
        catchError(() => {
          this.errorMessage.set('Não foi possível carregar notas internas.');
          return of(null);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => {
        const nextItems = page?.items ?? [];
        if (keepExisting && !nextItems.length && this.items().length) return;
        this.items.set(nextItems);
      });
  }
}
