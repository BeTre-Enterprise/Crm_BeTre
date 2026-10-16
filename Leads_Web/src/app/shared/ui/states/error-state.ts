import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-error-state',
  templateUrl: './error-state.html',
  styleUrl: './state.scss',
})
export class ErrorState {
  @Input() title = 'Não foi possível carregar os dados';
  @Input() message = 'Tente novamente em instantes.';
}
