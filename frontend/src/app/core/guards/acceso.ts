import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Sesion } from '@core/auth/sesion';

// Protege las rutas que requieren autenticación
export const autenticado: CanActivateFn = async () => {
  const auth = inject(Sesion);
  const router = inject(Router);

  return await auth.restaurar() || router.parseUrl('/acceso');
};

// Verifica los permisos requeridos por la ruta
export const permitido: CanActivateFn = route => {
  const auth = inject(Sesion);
  const router = inject(Router);
  const codigos: string[] = route.data['permisos'] ?? [];

  return auth.permite(...codigos) || router.parseUrl('/cuenta');
};