import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: ':id',
    canActivate: [permitido],
    data: { permisos: ['expedientes.consultar'] },
    loadComponent: () => import('./expediente').then(m => m.Expediente)
  }
];
