import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '@core/services/api';
import { Sesion } from '@core/auth/sesion';
import { Icono } from '@shared/components/icono/icono';
import { ListaAsistencia } from '@shared/components/lista-asistencia/lista-asistencia';
import { Pagina, Presencia, Servicio, Supervisor } from '@shared/models/comunes';
import { hoy } from '@shared/utilities/fechas';
import { Correccion } from './correccion';
import { MemoriaAsistencias, Pestana } from './memoria-asistencias';

@Component({
  selector: 'sp-asistencias',
  imports: [FormsModule, RouterLink, Icono, ListaAsistencia, Correccion],
  templateUrl: './asistencias.html',
  styleUrl: './asistencias.scss'
})
export class Asistencias {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private solicitud = 0;
  readonly permite = inject(Sesion).permite;
  readonly memoria = inject(MemoriaAsistencias).actual();
  readonly hoy = hoy();
  readonly pestanas = [
    { clave: 'diurna', nombre: 'Diurnas' },
    { clave: 'nocturna', nombre: 'Nocturnas' },
    { clave: 'faltas', nombre: 'Faltas' }
  ] as const;
  readonly servicios = signal<Servicio[]>([]);
  readonly supervisores = signal<Supervisor[]>([]);
  readonly pagina = signal<Pagina<Presencia> | undefined>(undefined);
  readonly cargando = signal(false);
  readonly original = signal<Presencia | null>(null);

  constructor() {
    if (this.permite('asistencias.consultar')) {
      void this.api.get<Servicio[]>('catalogos/servicios').then(r => this.servicios.set(r ?? []));
      void this.api.get<Supervisor[]>('catalogos/supervisores').then(r => this.supervisores.set(r ?? []));
      void this.cargar();
    }
  }

  get filtros() { return this.memoria.consultas[this.memoria.pestana]; }
  get faltas() { return this.memoria.pestana === 'faltas'; }

  cambiar(pestana: Pestana) {
    this.memoria.pestana = pestana;
    void this.cargar();
  }

  async cargar(pagina = 1) {
    const turno = ++this.solicitud;
    const f = this.filtros;
    this.pagina.set(undefined);
    if (!f.fecha || f.fecha > this.hoy) {
      this.cargando.set(false);
      return;
    }

    this.cargando.set(true);
    const datos = await this.api.get<Pagina<Presencia>>('asistencias', {
      desde: f.fecha, hasta: f.fecha, servicioId: f.servicioId, supervisorId: f.supervisorId,
      jornada: this.faltas ? f.jornada : this.memoria.pestana,
      estado: this.faltas ? 'falta' : 'asistencia', buscar: f.buscar.trim(), pagina
    });
    if (turno === this.solicitud) {
      this.pagina.set(datos);
      this.cargando.set(false);
    }
  }

  corregir(fila: Presencia | null) {
    this.original.set(fila);
    if (!fila) void this.cargar();
    window.scrollTo(0, 0);
  }

  continuar(fila: Presencia) {
    this.memoria.continuar(fila);
    void this.router.navigateByUrl('/asistencias/registrar');
  }
}
