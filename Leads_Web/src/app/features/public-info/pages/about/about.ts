import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_BRANDING } from '@shared/branding/app-branding';

@Component({
  selector: 'app-about',
  imports: [RouterLink],
  templateUrl: './about.html',
  styleUrl: './about.scss',
})
export class AboutPage {
  // Endereços institucionais vêm da marca, não da tela: eram a mesma string escrita aqui e
  // em outros lugares, e trocar o domínio significava procurar por "betre.com.br".
  protected readonly branding = APP_BRANDING;
}
