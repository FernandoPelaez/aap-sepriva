import { afterRenderEffect, Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { Icono } from '@shared/components/icono/icono';
import { Servicio, Supervisor } from '@shared/models/comunes';
import { hoy } from '@shared/utilities/fechas';
import { Menu } from '@shared/components/menu/menu';
import { NuevoServicio } from './nuevo-servicio';
import { ListaCaptura } from './lista-captura';
import { MemoriaAsistencias } from './memoria-asistencias';
import { SeccionServicio } from './seccion-servicio';

@Component({
  selector: 'sp-registro',
  imports: [Menu, FormsModule, RouterLink, Icono, SeccionServicio, NuevoServicio],
  providers: [ListaCaptura],
  templateUrl: './registro.html',
  styleUrl: './registro.scss'
})
export class Registro {
  private readonly api = inject(Api);
  private readonly memoria = inject(MemoriaAsistencias).actual();
  private readonly campo = viewChild<ElementRef<HTMLInputElement>>('buscarServicio');
  private turno = 0;
  readonly permite = inject(Sesion).permite;
  readonly lista = inject(ListaCaptura);
  readonly datos = this.memoria.captura;
  readonly hoy = hoy();
  readonly servicios = signal<Servicio[]>([]);
  readonly supervisores = signal<Supervisor[]>([]);
  readonly cargando = signal(false);
  readonly error = signal(false);
  readonly selector = signal(false);
  readonly nuevo = signal(false);
  readonly busqueda = signal('');
  readonly activos = computed(() => this.servicios().filter(s => s.activo));
  readonly disponibles = computed(() => {
    const incluidos = new Set(this.lista.grupos().map(g => g.servicio.id));
    return this.activos().filter(s => !incluidos.has(s.id));
  });
  readonly opciones = computed(() => {
    const termino = this.busqueda().trim().toLowerCase();
    return this.disponibles().filter(s => (s.clave + ' ' + s.nombre).toLowerCase().includes(termino));
  });

  constructor() {
    afterRenderEffect(() => this.campo()?.nativeElement.focus());
    void this.catalogos();
  }

  get fechaValida() { return !!this.datos.fecha && this.datos.fecha <= this.hoy; }

  get completo() {
    return this.fechaValida && !!this.datos.jornada && !!this.datos.supervisorId &&
      !this.cargando() && !this.error();
  }

  async catalogos() {
    const turno = ++this.turno;
    this.lista.limpiar();
    this.selector.set(false);
    this.error.set(false);
    this.cargando.set(true);
    const [servicios, supervisores] = await Promise.all([
      this.api.get<Servicio[]>('catalogos/servicios'),
      this.api.get<Supervisor[]>('catalogos/supervisores', { fecha: this.fechaValida ? this.datos.fecha : null })
    ]);
    if (turno !== this.turno) return;
    this.cargando.set(false);
    if (!servicios || !supervisores) {
      this.error.set(true);
      return;
    }
    this.servicios.set(servicios);
    this.supervisores.set(supervisores.filter(s => s.activo && s.vigente));
    if (this.datos.supervisorId && !this.supervisores().some(s => s.id === this.datos.supervisorId)) {
      this.datos.supervisorId = null;
      this.api.avisos.mostrar('El supervisor de la lista está inactivo o no tiene un periodo válido para esa fecha.', true);
    }
    this.cambiar();
  }

  cambiar() {
    this.selector.set(false);
    const { fecha, supervisorId, jornada } = this.datos;
    if (!this.completo || !supervisorId || !jornada) {
      this.lista.limpiar();
      return;
    }
    this.memoria.volverA(jornada, fecha);
    void this.lista.recuperar({ fecha, supervisorId, jornada }, this.servicios());
  }

  alta(servicio: Servicio) {
    this.nuevo.set(false);
    this.servicios.update(lista => [...lista, servicio]);
    this.agregar(servicio);
    this.api.avisos.mostrar('Servicio registrado y agregado a la lista.');
  }

  alternar() {
    this.busqueda.set('');
    this.selector.update(valor => !valor);
  }

  agregar(servicio: Servicio) {
    this.lista.agregar(servicio);
    this.selector.set(false);
  }
}
