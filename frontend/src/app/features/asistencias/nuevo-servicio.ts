import { afterNextRender, Component, ElementRef, inject, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '@core/services/api';
import { Servicio } from '@shared/models/comunes';

@Component({ selector: 'sp-nuevo-servicio', imports: [FormsModule], templateUrl: './nuevo-servicio.html' })
export class NuevoServicio {
  readonly api = inject(Api);
  private readonly dialogo = viewChild.required<ElementRef<HTMLDialogElement>>('dialogo');
  readonly cerrar = output<void>();
  readonly creado = output<Servicio>();
  readonly guardando = signal(false);
  readonly error = signal(false);
  clave = '';
  nombre = '';

  constructor() { afterNextRender(() => this.dialogo().nativeElement.showModal()); }

  async guardar() {
    if (!this.clave.trim() || !this.nombre.trim() || this.guardando()) return;
    const datos = { clave: this.clave.trim().toUpperCase(), nombre: this.nombre.trim() };
    this.guardando.set(true);
    const id = await this.api.post<number>('catalogos/servicios', datos);
    this.guardando.set(false);
    this.error.set(!id);
    if (id) this.creado.emit({ id, ...datos, activo: true, tipo: 'permanente' });
  }
}
