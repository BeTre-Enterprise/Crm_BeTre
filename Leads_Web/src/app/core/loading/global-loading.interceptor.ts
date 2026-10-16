import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { finalize } from 'rxjs';

import { GlobalLoadingService } from './global-loading.service';
import { SKIP_GLOBAL_LOADING } from './skip-global-loading.context';

export const globalLoadingInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.context.get(SKIP_GLOBAL_LOADING)) {
    return next(request);
  }

  const loading = inject(GlobalLoadingService);
  loading.start();
  return next(request).pipe(finalize(() => loading.stop()));
};
