import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: ['inicio.consultar'] },
    loadComponent: () => import('./dashboard').then(m => m.Dashboard)
  }
];
