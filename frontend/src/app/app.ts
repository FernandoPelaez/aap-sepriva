import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Avisos } from './core/services/avisos';

@Component({ selector: 'sp-root', imports: [RouterOutlet], templateUrl: './app.html' })
export class App {
  readonly avisos = inject(Avisos);
}
