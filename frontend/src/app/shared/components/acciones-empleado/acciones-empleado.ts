import { Component, inject, input, output } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Sesion } from '@core/auth/sesion';
import { Documentos } from '@core/services/documentos';
import { Menu } from '../menu/menu';

@Component({ selector: 'sp-acciones-empleado', imports: [Menu, RouterLink], templateUrl: './acciones-empleado.html' })
export class AccionesEmpleado {
  private readonly router = inject(Router);
  readonly permite = inject(Sesion).permite;
  readonly pdf = inject(Documentos);
  readonly id = input.required<number>();
  readonly numero = input.required<string>();
  readonly activo = input.required<boolean>();
  readonly expediente = input(false);
  readonly accion = output<string>();

  movimiento(tipo: string) {
    if (this.expediente()) this.accion.emit(tipo);
    else void this.router.navigate(['/expedientes', this.id()], { queryParams: { accion: tipo } });
  }
}
