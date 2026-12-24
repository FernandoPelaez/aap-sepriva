import { Routes } from '@angular/router';
import { autenticado, permitido } from './core/guards/acceso';
import { MainLayout } from './layout/main-layout/main-layout';

export const routes: Routes = [
  { path: 'acceso', loadComponent: () => import('./core/auth/acceso').then(m => m.Acceso) },
  {
    path: '', canActivate: [autenticado], component: MainLayout,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'inicio' },
      { path: 'inicio', loadChildren: () => import('./features/dashboard/dashboard.routes').then(m => m.routes) },
      { path: 'empleados', loadChildren: () => import('./features/empleados/empleados.routes').then(m => m.routes) },
      { path: 'expedientes', loadChildren: () => import('./features/expedientes/expedientes.routes').then(m => m.routes) },
      { path: 'asistencias', loadChildren: () => import('./features/asistencias/asistencias.routes').then(m => m.routes) },
      { path: 'reportes', loadChildren: () => import('./features/reportes/reportes.routes').then(m => m.routes) },
      { path: 'whatsapp', canActivate: [permitido], data: { permisos: ['whatsapp.consultar'] },
        loadComponent: () => import('./features/whatsapp/whatsapp').then(m => m.WhatsApp) },
      { path: 'usuarios', loadChildren: () => import('./features/usuarios/usuarios.routes').then(m => m.routes) },
      { path: 'configuracion', loadChildren: () => import('./features/configuracion/configuracion.routes').then(m => m.routes) },
      { path: 'cuenta', loadChildren: () => import('./features/cuenta/cuenta.routes').then(m => m.routes) }
    ]
  },
  { path: '**', redirectTo: '' }
];
