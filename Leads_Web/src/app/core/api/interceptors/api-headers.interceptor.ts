import { HttpInterceptorFn } from '@angular/common/http';

export const apiHeadersInterceptor: HttpInterceptorFn = (request, next) => {
  const apiRequest = request.clone({
    setHeaders: {
      Accept: 'application/json',
    },
  });

  return next(apiRequest);
};
