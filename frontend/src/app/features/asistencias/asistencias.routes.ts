import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: ['asistencias.consultar', 'asistencias.registrar', 'asistencias.corregir'] },
    loadComponent: () => import('./asistencias').then(m => m.Asistencias)
  }
];
