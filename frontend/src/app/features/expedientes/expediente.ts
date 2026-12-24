import { AccionesEmpleado } from '@shared/components/acciones-empleado/acciones-empleado';
import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { Imagen } from '@shared/components/imagen/imagen';
import { ListaAsistencia } from '@shared/components/lista-asistencia/lista-asistencia';
import { Pagina, Presencia } from '@shared/models/comunes';
import { fecha, hoy } from '@shared/utilities/fechas';
import { Detalle } from './expediente.model';

@Component({
  selector: 'sp-expediente', imports: [AccionesEmpleado, Actualizar, FormsModule, RouterLink, Imagen, ListaAsistencia],
  templateUrl: './expediente.html', styleUrl: './expediente.scss'
})
export class Expediente {
  private readonly api = inject(Api);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id');
  readonly permite = inject(Sesion).permite;
  readonly detalle = signal<Detalle | undefined>(undefined);
  readonly ocupado = signal(false);
  readonly faltas = signal<Pagina<Presencia> | undefined>(undefined);
  readonly consultando = signal(false);
  readonly fecha = fecha;
  readonly hoy = hoy();
  accion = '';
  dia = '';
  motivo = '';

  constructor() {
    const accion = inject(ActivatedRoute).snapshot.queryParamMap.get('accion');
    void this.cargar().then(() => {
      const e = this.detalle();
      if (e && accion === (e.activo ? 'baja' : 'reingreso') && this.permite('empleados.' + accion))
        this.accion = accion;
    });
  }

  actualizar = async () => {
    await this.cargar();
    if (this.faltas()) await this.consultarFaltas(this.faltas()?.pagina);
  };

  async cargar() {
    const detalle = await this.api.get<Detalle>('empleados/' + this.id);
    if (detalle) {
      if (this.accion && this.detalle()?.activo !== detalle.activo) {
        if (!confirm('Cambió el estado del empleado. ¿Descartar el movimiento pendiente y actualizar?')) return;
        this.accion = '';
        this.dia = this.motivo = '';
      }
      this.detalle.set(detalle);
    }
  }

  async consultarFaltas(pagina = 1) {
    if (this.consultando() || !this.permite('asistencias.consultar')) return;
    this.consultando.set(true);
    this.faltas.set(await this.api.get<Pagina<Presencia>>('asistencias/faltas/empleado/' + this.id, { pagina }));
    this.consultando.set(false);
  }

  async guardar() {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    const id = await this.api.post('empleados/' + this.id + '/' + this.accion, {
      fecha: this.dia, motivo: this.accion === 'baja' ? this.motivo : null
    });
    if (id) {
      this.accion = this.dia = this.motivo = '';
      this.api.avisos.mostrar('Movimiento laboral registrado.');
      await this.cargar();
    }
    this.ocupado.set(false);
  }
}
