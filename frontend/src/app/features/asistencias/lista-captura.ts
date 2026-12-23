import { computed, inject, Injectable, signal } from '@angular/core';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { EstadoAsistencia, Jornada, Persona, Presencia, Servicio } from '@shared/models/comunes';

export interface Contexto {
  fecha: string;
  supervisorId: number;
  jornada: Jornada;
}

export interface Marca {
  servicio: Servicio;
  persona: Persona;
  estado: EstadoAsistencia;
}

type Fila = Pick<Presencia, 'empleadoId' | 'numeroEmpleado' | 'empleado' | 'estado'>;
export interface Grupo {
  servicio: Servicio;
  empleados: Fila[];
}

@Injectable()
export class ListaCaptura {
  private readonly api = inject(Api);
  private turno = 0;
  private contexto?: Contexto;
  readonly puedeConsultar = inject(Sesion).permite('asistencias.consultar');
  readonly grupos = signal<Grupo[]>([]);
  readonly cargando = signal(false);
  readonly guardando = signal(false);
  readonly error = signal(false);
  readonly resumen = computed(() => {
    const grupos = this.grupos();
    const filas = grupos.flatMap(g => g.empleados);
    const faltas = filas.filter(e => e.estado === 'falta').length;
    return { servicios: grupos.length, asistencias: filas.length - faltas, faltas };
  });

  limpiar() {
    this.turno++;
    this.contexto = undefined;
    this.grupos.set([]);
    this.error.set(false);
    this.cargando.set(false);
  }

  async recuperar(contexto: Contexto, servicios: Servicio[]) {
    this.limpiar();
    this.contexto = contexto;
    if (!this.puedeConsultar) return;
    const turno = this.turno;
    this.cargando.set(true);
    const filas = await this.api.get<Presencia[]>('asistencias/lista', { ...contexto });
    if (turno !== this.turno) return;
    this.cargando.set(false);
    if (!filas) {
      this.error.set(true);
      return;
    }
    const porServicio = new Map<number, Grupo>();
    for (const fila of filas) {
      // Un servicio histórico puede estar desactivado o haberse creado en otra sesión.
      const servicio = servicios.find(s => s.id === fila.servicioId);
      if (!servicio) {
        this.error.set(true);
        return;
      }
      const grupo = porServicio.get(servicio.id) ?? { servicio, empleados: [] as Fila[] };
      grupo.empleados.push(fila);
      porServicio.set(servicio.id, grupo);
    }
    this.grupos.set([...porServicio.values()]);
  }

  agregar(servicio: Servicio) {
    if (!this.contexto || !servicio.activo || this.guardando() || this.cargando() || this.error()) return;
    if (this.grupos().some(g => g.servicio.id === servicio.id)) return;
    this.grupos.update(grupos => [...grupos, { servicio, empleados: [] }]);
  }

  retirar(id: number) {
    if (!this.guardando()) this.grupos.update(grupos =>
      grupos.filter(g => g.servicio.id !== id || g.empleados.length > 0));
  }

  async registrar({ servicio, persona, estado }: Marca) {
    const contexto = this.contexto;
    if (!contexto || this.guardando() || this.cargando() || this.error()) return;
    const grupo = this.grupos().find(g => g.servicio.id === servicio.id);
    if (!grupo?.servicio.activo) return;
    if (grupo.empleados.some(e => e.empleadoId === persona.id)) {
      this.api.avisos.mostrar('El empleado ya tiene un registro en este servicio. Usa Corregir para cambiarlo.', true);
      return;
    }

    this.guardando.set(true);
    const id = await this.api.post('asistencias', {
      ...contexto, servicioId: servicio.id, empleadoId: persona.id, estado
    });
    this.guardando.set(false);
    if (!id || this.contexto !== contexto) return;

    const fila = { empleadoId: persona.id, numeroEmpleado: persona.numeroEmpleado,
      empleado: persona.nombreCompleto, estado };
    this.grupos.update(grupos => grupos.map(g => g === grupo
      ? { servicio, empleados: [...g.empleados, fila] } : g));
    this.api.avisos.mostrar(estado === 'falta' ? 'Falta registrada.' : 'Asistencia registrada.');
  }
}
