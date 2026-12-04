import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { environment } from '../environments/environment';
import { apiContextInterceptor } from './core/api-context.interceptor';
import { APP_ENVIRONMENT } from './core/app-environment';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([apiContextInterceptor])),
    { provide: APP_ENVIRONMENT, useValue: environment },
  ],
};
