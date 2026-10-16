import { Component, Input } from '@angular/core';

import { APP_BRANDING } from '@shared/branding/app-branding';

@Component({
  selector: 'app-betre-logo',
  templateUrl: './betre-logo.html',
  styleUrl: './betre-logo.scss',
})
export class BetreLogo {
  protected readonly branding = APP_BRANDING;
  @Input() showWordmark = true;
  @Input() tone: 'light' | 'dark' = 'light';
}
