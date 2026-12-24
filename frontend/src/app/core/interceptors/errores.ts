import { inject } from '@angular/core';
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { Avisos } from '@core/services/avisos';

// Gestiona los errores de las solicitudes HTTP
export const errores: HttpInterceptorFn = (req, next) => {
  const avisos = inject(Avisos);
  const router = inject(Router);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Mensajes asociados a los códigos de estado HTTP
      const mensajes: Record<number, string> = {
        0: 'No hay conexión con el servidor.',
        401: 'La sesión ha terminado. Inicia sesión de nuevo.',
        403: 'Tu cuenta no tiene permiso para esta operación.',
        413: 'El archivo supera el tamaño permitido.',
        429: 'Demasiados intentos. Espera un minuto.'
      };

      // Gestiona las sesiones expiradas
      if (error.status === 401 && req.url !== '/api/sesion/entrar') {
        if (req.url !== '/api/sesion') {
          avisos.mostrar(mensajes[401], true);
          void router.navigateByUrl('/acceso');
        }
      } else {
        const body = error.error?.mensaje;

        const mensaje = typeof body === 'string'
          ? body
          : mensajes[error.status] ?? 'No se completó la operación.';

        avisos.mostrar(mensaje, true);
      }

      // Propaga el error al consumidor de la solicitud
      return throwError(() => error);
    })
  );
};