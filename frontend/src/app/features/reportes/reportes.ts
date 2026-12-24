import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '@core/services/api';
import { Buscador } from '@shared/components/buscador/buscador';
import { Paginador } from '@shared/components/paginador/paginador';
import { ListaAsistencia } from '@shared/components/lista-asistencia/lista-asistencia';
import { Pagina, Persona, Presencia, Servicio } from '@shared/models/comunes';
import { fecha, hoy, rango } from '@shared/utilities/fechas';

interface Laboral {
  numeroEmpleado: string;
  nombreCompleto: string;
  estado: string;
  fecha: string | null;
  baja: string | null;
  antiguedad: string | null;
}

@Component({
  selector: 'sp-reportes', imports: [Actualizar, FormsModule, Buscador, ListaAsistencia, Paginador],
  templateUrl: './reportes.html'
})
export class Reportes {
  private readonly api = inject(Api);
  readonly fecha = fecha;
  readonly servicios = signal<Servicio[]>([]);
  readonly asistencias = signal<Pagina<Presencia> | undefined>(undefined);
  readonly laboral = signal<Pagina<Laboral> | undefined>(undefined);
  private turno = 0;
  tipo = 'asistencias';
  periodo = 'diaria';
  dia = hoy();
  desde = this.dia.slice(0, 8) + '01';
  hasta = this.dia;
  persona: Persona | null = null;
  servicioId: number | null = null;

  constructor() {
    void this.api.get<Servicio[]>('catalogos/servicios').then(r => this.servicios.set(r ?? []));
    void this.consultar();
  }

  get fechas() { return this.tipo === 'altas' || this.tipo === 'bajas' ||
    (this.tipo === 'asistencias' && this.periodo === 'intervalo'); }

  limpiar() {
    this.turno++;
    this.asistencias.set(undefined);
    this.laboral.set(undefined);
  }

  actualizar = async () => {
    const pagina = this.asistencias()?.pagina ?? this.laboral()?.pagina;
    await Promise.all([this.consultar(pagina), this.api.get<Servicio[]>('catalogos/servicios')
      .then(r => { if (r) this.servicios.set(r); })]);
  };

  async consultar(pagina = 1) {
    this.limpiar();
    const turno = this.turno;
    if (this.tipo === 'asistencias') {
      if (!this.fechas && !this.dia) return;
      const fechas = this.fechas ? { desde: this.desde, hasta: this.hasta } : rango(this.dia, this.periodo);
      const r = await this.api.get<Pagina<Presencia>>('asistencias', {
        ...fechas, empleadoId: this.persona?.id, servicioId: this.servicioId, pagina
      });
      if (turno === this.turno) this.asistencias.set(r);
    } else {
      const r = await this.api.get<Pagina<Laboral>>('reportes/laboral', {
        tipo: this.tipo, desde: this.desde, hasta: this.hasta, pagina
      });
      if (turno === this.turno) this.laboral.set(r);
    }
  }
}
