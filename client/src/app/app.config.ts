import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { unauthorizedInterceptor } from './core/interceptors/unauthorized.interceptor';
import { provideRouter } from '@angular/router';
import { providePrimeNG } from 'primeng/config';
import Aura from '@primeuix/themes/aura';
import { routes } from './app.routes';
import { AuthStore } from './core/stores/auth.store';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([unauthorizedInterceptor])), // AuthStore needs HttpClient
    // asks the API who is logged in before any page shows, so the guard knows the answer
    provideAppInitializer(() => inject(AuthStore).loadUser()),
    providePrimeNG({
      theme: {
        preset: Aura,
        options: { darkModeSelector: false } // always light
      }
    })
  ],
};

