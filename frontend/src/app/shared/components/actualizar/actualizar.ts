import { Component, input, signal } from '@angular/core';
import { Icono } from '../icono/icono';

@Component({ selector: 'sp-actualizar', imports: [Icono], templateUrl: './actualizar.html', styleUrl: './actualizar.scss' })
export class Actualizar {
  readonly tarea = input.required<() => Promise<unknown>>();
  readonly ocupado = input(false);
  readonly cargando = signal(false);

  async ejecutar() {
    if (this.ocupado() || this.cargando()) return;
    this.cargando.set(true);
    try { await this.tarea()(); }
    finally { this.cargando.set(false); }
  }
}
