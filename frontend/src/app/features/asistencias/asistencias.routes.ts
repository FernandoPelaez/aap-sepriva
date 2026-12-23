import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: 'registrar',
    canActivate: [permitido],
    data: { permisos: ['asistencias.registrar'] },
    loadComponent: () => import('./registro').then(m => m.Registro)
  },
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: ['asistencias.consultar', 'asistencias.registrar', 'asistencias.corregir'] },
    loadComponent: () => import('./asistencias').then(m => m.Asistencias)
  }
];
