import { Component, input, signal } from '@angular/core';
import { Icono } from '../icono/icono';

@Component({ selector: 'sp-visor', imports: [Icono], templateUrl: './visor.html', styleUrl: './visor.scss' })
export class Visor {
  readonly campo = input.required<HTMLInputElement>();
  readonly visible = signal(false);

  alternar() {
    this.visible.update(valor => !valor);
    this.campo().type = this.visible() ? 'text' : 'password';
  }
}
