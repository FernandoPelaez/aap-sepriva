import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: [] },
    loadComponent: () => import('./cuenta').then(m => m.Cuenta)
  }
];
