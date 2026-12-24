import { AccionesEmpleado } from '@shared/components/acciones-empleado/acciones-empleado';
import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '@core/services/api';
import { Sesion } from '@core/auth/sesion';
import { Icono } from '@shared/components/icono/icono';
import { Paginador } from '@shared/components/paginador/paginador';
import { Pagina, Persona } from '@shared/models/comunes';
import { fecha } from '@shared/utilities/fechas';

interface Fila extends Persona { activo: boolean; fechaIngresoActual: string; antiguedadDias: number }

@Component({
  selector: 'sp-empleados', imports: [AccionesEmpleado, Actualizar, RouterLink, FormsModule, Icono, Paginador],
  templateUrl: './empleados.html'
})
export class Empleados {
  private readonly api = inject(Api);
  readonly permite = inject(Sesion).permite;
  readonly datos = signal<Pagina<Fila> | undefined>(undefined);
  readonly fecha = fecha;
  buscar = '';
  activo = '';
  private solicitud = 0;

  constructor() { void this.cargar(); }

  actualizar = () => this.cargar(this.datos()?.pagina);

  async cargar(pagina = 1) {
    const actual = ++this.solicitud;
    const lista = await this.api.get<Pagina<Fila>>('empleados', { buscar: this.buscar, activo: this.activo, pagina });
    if (actual === this.solicitud) this.datos.set(lista);
  }
}
