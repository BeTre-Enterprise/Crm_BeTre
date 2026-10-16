import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
  inject,
} from '@angular/core';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';
import { configureApiRootUrl } from './core/api/config/api-root-url';
import { apiHeadersInterceptor } from './core/api/interceptors/api-headers.interceptor';
import { ApiConfiguration } from './core/api/generated/api-configuration';
import { initializeAuthSession } from './core/auth/auth.initializer';
import { authInterceptor } from './core/interceptors/auth.interceptor';
import { errorInterceptor } from './core/interceptors/error.interceptor';
import { globalLoadingInterceptor } from './core/loading/global-loading.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(
      withInterceptors([
        globalLoadingInterceptor,
        apiHeadersInterceptor,
        authInterceptor,
        errorInterceptor,
      ]),
    ),
    provideAppInitializer(() => {
      configureApiRootUrl(inject(ApiConfiguration));
      return initializeAuthSession();
    }),
  ],
};
