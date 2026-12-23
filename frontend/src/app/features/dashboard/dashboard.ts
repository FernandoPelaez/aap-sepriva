import { Component, inject, signal } from '@angular/core';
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
  selector: 'sp-dashboard', imports: [RouterLink, Icono],
  templateUrl: './dashboard.html', styleUrl: './dashboard.scss'
})
export class Dashboard {
  private readonly api = inject(Api);
  readonly permite = inject(Sesion).permite;
  readonly datos = signal<Resumen | null>(null);
  readonly fecha = fecha;

  constructor() {
    void this.api.get<Resumen>('reportes/inicio').then(r => this.datos.set(r ?? null));
  }
}
