import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: ['empleados.listar'] },
    loadComponent: () => import('./empleados').then(m => m.Empleados)
  },
  {
    path: 'nuevo',
    canActivate: [permitido],
    data: { permisos: ['empleados.alta'] },
    loadComponent: () => import('./formulario').then(m => m.Formulario)
  },
  {
    path: 'editar/:id',
    canActivate: [permitido],
    data: { permisos: ['expedientes.editar'] },
    loadComponent: () => import('./formulario').then(m => m.Formulario)
  }
];
