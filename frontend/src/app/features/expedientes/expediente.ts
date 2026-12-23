import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { Imagen } from '@shared/components/imagen/imagen';
import { fecha, hoy } from '@shared/utilities/fechas';
import { Detalle } from './expediente.model';

@Component({
  selector: 'sp-expediente', imports: [FormsModule, RouterLink, Imagen],
  templateUrl: './expediente.html', styleUrl: './expediente.scss'
})
export class Expediente {
  private readonly api = inject(Api);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id');
  readonly permite = inject(Sesion).permite;
  readonly detalle = signal<Detalle | undefined>(undefined);
  readonly ocupado = signal(false);
  readonly fecha = fecha;
  readonly hoy = hoy();
  accion = '';
  dia = '';
  motivo = '';

  constructor() { void this.cargar(); }

  async cargar() {
    this.detalle.set(await this.api.get<Detalle>('empleados/' + this.id));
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
