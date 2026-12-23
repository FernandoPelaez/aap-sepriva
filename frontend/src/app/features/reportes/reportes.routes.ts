import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: ['reportes.consultar'] },
    loadComponent: () => import('./reportes').then(m => m.Reportes)
  }
];
