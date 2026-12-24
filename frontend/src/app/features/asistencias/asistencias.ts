import { Menu } from '@shared/components/menu/menu';
import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Documentos } from '@core/services/documentos';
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
  imports: [Menu, Actualizar, FormsModule, RouterLink, Icono, ListaAsistencia, Correccion],
  templateUrl: './asistencias.html',
  styleUrl: './asistencias.scss'
})
export class Asistencias {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private solicitud = 0;
  readonly permite = inject(Sesion).permite;
  readonly memoria = inject(MemoriaAsistencias).actual();
  readonly pdf = inject(Documentos);
  readonly hoy = hoy();
  readonly rutaPdf = signal('');
  busquedaConsultada = '';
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

  get hasta() { return this.faltas && this.filtros.hasta || this.filtros.fecha; }
  get invalido() { return !this.filtros.fecha || this.hasta < this.filtros.fecha || this.hasta > this.hoy; }
  actualizar = async () => {
    await Promise.all([this.cargar(this.pagina()?.pagina),
      this.api.get<Servicio[]>('catalogos/servicios').then(r => { if (r) this.servicios.set(r); }),
      this.api.get<Supervisor[]>('catalogos/supervisores').then(r => { if (r) this.supervisores.set(r); })]);
  };

  cambiar(pestana: Pestana) {
    this.memoria.pestana = pestana;
    void this.cargar();
  }

  async cargar(pagina = 1) {
    const turno = ++this.solicitud;
    const f = this.filtros;
    this.pagina.set(undefined);
    if (this.invalido) {
      this.cargando.set(false);
      return;
    }

    this.cargando.set(true);
    const filtros = {
      desde: f.fecha, hasta: this.hasta, servicioId: f.servicioId, supervisorId: f.supervisorId,
      jornada: this.faltas ? f.jornada : this.memoria.pestana,
      estado: this.faltas ? 'falta' : 'asistencia', buscar: f.buscar.trim()
    };
    const datos = await this.api.get<Pagina<Presencia>>('asistencias', { ...filtros, pagina });
    if (turno === this.solicitud) {
      const params = new URLSearchParams();
      for (const [k, v] of Object.entries(filtros)) if (v) params.set(k, String(v));
      this.busquedaConsultada = filtros.buscar;
      this.rutaPdf.set('asistencias/pdf?' + params);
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
