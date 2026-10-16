import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { ThemeService } from '@core/theme/theme.service';

import { ToastViewport } from './shared/ui/toast/toast-viewport';
import { GlobalLoading } from './shared/ui/global-loading/global-loading';
import { ConcurrencyConflictPrompt } from './shared/ui/concurrency-conflict/concurrency-conflict-prompt';

@Component({
  selector: 'app-root',
  imports: [ConcurrencyConflictPrompt, GlobalLoading, RouterOutlet, ToastViewport],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  // O serviço aplica o tema ao documento e acompanha a mudança do sistema operacional.
  // Injetar aqui garante que ele exista durante toda a vida da aplicação.
  private readonly theme = inject(ThemeService);
}
