import { Component, inject } from '@angular/core';

import { GlobalLoadingService } from '@core/loading/global-loading.service';
import { BRAND_ASSETS } from '@shared/branding/brand-assets';

@Component({
  selector: 'app-global-loading',
  templateUrl: './global-loading.html',
  styleUrl: './global-loading.scss',
})
export class GlobalLoading {
  protected readonly brandAssets = BRAND_ASSETS;
  protected readonly loading = inject(GlobalLoadingService);
}
