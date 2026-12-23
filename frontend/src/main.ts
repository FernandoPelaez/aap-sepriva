import { bootstrapApplication } from '@angular/platform-browser';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { App } from './app/app';
import { routes } from './app/app.routes';
import { errores } from './app/core/interceptors/errores';

bootstrapApplication(App, {
  providers: [
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([errores]))
  ]
}).catch(() => { document.body.innerText = 'No se pudo iniciar Sepriva Gestión. Actualiza la página.'; });
