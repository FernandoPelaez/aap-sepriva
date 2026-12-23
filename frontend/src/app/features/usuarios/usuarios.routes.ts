import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: ['usuarios.gestionar', 'roles.gestionar', 'auditoria.consultar'] },
    loadComponent: () => import('./usuarios').then(m => m.Usuarios)
  }
];
