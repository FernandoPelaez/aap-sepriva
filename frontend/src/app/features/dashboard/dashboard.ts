import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { Icono } from '@shared/components/icono/icono';
import { Persona } from '@shared/models/comunes';
import { fecha } from '@shared/utilities/fechas';

interface Movimiento extends Persona { fecha: string; tipo: string }
interface Resumen {
  total: number;
  activos: number;
  inactivos: number;
  asistencias: number;
  fecha: string;
  altas: Movimiento[];
  bajas: Movimiento[];
}

@Component({
  selector: 'sp-dashboard', imports: [Actualizar, RouterLink, Icono],
  templateUrl: './dashboard.html', styleUrl: './dashboard.scss'
})
export class Dashboard {
  private readonly api = inject(Api);
  readonly permite = inject(Sesion).permite;
  readonly datos = signal<Resumen | null>(null);
  readonly fecha = fecha;
  readonly fechaActual = computed(() => {
    const dia = this.datos()?.fecha;
    return dia ? new Intl.DateTimeFormat('es-MX', { dateStyle: 'full', timeZone: 'UTC' })
      .format(new Date(dia + 'T00:00:00Z')) : '';
  });

  constructor() { void this.actualizar(); }

  actualizar = async () => {
    const resumen = await this.api.get<Resumen>('reportes/inicio');
    if (resumen) this.datos.set(resumen);
  }
}
