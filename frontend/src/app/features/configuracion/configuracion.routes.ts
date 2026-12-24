import { Routes } from '@angular/router';
import { permitido } from '@core/guards/acceso';

export const routes: Routes = [
  {
    path: '',
    canActivate: [permitido],
    data: { permisos: ['empresa.gestionar', 'servicios.gestionar', 'supervisores.gestionar', 'respaldos.consultar', 'respaldos.generar', 'whatsapp.configurar'] },
    loadComponent: () => import('./configuracion').then(m => m.Configuracion)
  }
];
