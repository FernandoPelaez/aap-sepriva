import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class Avisos {
  readonly actual = signal<{ texto: string; error: boolean } | null>(null);
  private timer?: number;

  mostrar(texto: string, error = false) {
    this.limpiar();
    this.actual.set({ texto, error });
    this.timer = window.setTimeout(() => this.limpiar(), error ? 8000 : 4200);
  }

  limpiar() {
    window.clearTimeout(this.timer);
    this.actual.set(null);
  }
}
