import { Component, inject, input, OnChanges, OnDestroy, output, signal } from '@angular/core';
import { Api } from '@core/services/api';
import { Persona } from '@shared/models/comunes';

@Component({ selector: 'sp-buscador', templateUrl: './buscador.html', styleUrl: './buscador.scss' })
export class Buscador implements OnChanges, OnDestroy {
  private readonly api = inject(Api);
  readonly dia = input('');
  readonly etiqueta = input('Buscar por nombre o número');
  readonly accion = input('');
  readonly contexto = input('');
  readonly bloqueado = input(false);
  readonly elegir = output<Persona>();
  readonly opciones = signal<Persona[] | null>(null);
  readonly texto = signal('');
  private turno = 0;
  private timer = 0;

  buscar(valor: string) {
    this.limpiar();
    this.texto.set(valor);
    if (valor.trim().length < 2) return;
    const turno = this.turno;
    this.timer = window.setTimeout(async () => {
      const ruta = this.dia() ? 'asistencias/personas' : 'reportes/personas';
      const rows = await this.api.get<Persona[]>(ruta, { nombre: valor, fecha: this.dia() });
      if (turno === this.turno && rows) this.opciones.set(rows);
    }, 250);
  }

  seleccionar(p: Persona) {
    if (this.bloqueado()) return;
    this.limpiar();
    this.elegir.emit(p);
  }

  limpiar() {
    this.turno++;
    window.clearTimeout(this.timer);
    this.texto.set('');
    this.opciones.set(null);
  }

  ngOnChanges() { this.limpiar(); }
  ngOnDestroy() { this.limpiar(); }
}
