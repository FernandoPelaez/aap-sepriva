import { computed, inject, Injectable } from '@angular/core';
import { Sesion } from '@core/auth/sesion';
import { Jornada, Presencia } from '@shared/models/comunes';
import { hoy } from '@shared/utilities/fechas';

export type Pestana = Jornada | 'faltas';

export interface Encabezado {
  fecha: string;
  supervisorId: number | null;
  jornada: Jornada | '';
}

function filtros() {
  return { fecha: hoy(), hasta: '', servicioId: null as number | null, supervisorId: null as number | null,
    buscar: '', jornada: '' as Jornada | '' };
}

class Preferencias {
  pestana: Pestana = 'diurna';
  readonly consultas = { diurna: filtros(), nocturna: filtros(), faltas: filtros() };
  captura: Encabezado = { fecha: hoy(), supervisorId: null, jornada: '' };

  continuar(fila: Presencia) {
    this.captura = { fecha: fila.fecha, supervisorId: fila.supervisorId, jornada: fila.jornada };
  }

  volverA(jornada: Jornada, fecha: string) {
    this.pestana = jornada;
    this.consultas[jornada].fecha = fecha;
  }
}

@Injectable({ providedIn: 'root' })
export class MemoriaAsistencias {
  private readonly sesion = inject(Sesion);

  // Los filtros pertenecen solo a la sesión actual. Los registros se recuperan de la API.
  readonly actual = computed(() => {
    this.sesion.perfil();
    return new Preferencias();
  });
}
