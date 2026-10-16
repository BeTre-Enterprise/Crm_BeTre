import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-loading-state',
  templateUrl: './loading-state.html',
  styleUrl: './state.scss',
})
export class LoadingState {
  @Input() message = 'Carregando dados...';
}
