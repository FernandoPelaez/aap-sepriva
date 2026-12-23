import { Component, input, output } from '@angular/core';
import { Pagina } from '@shared/models/comunes';

@Component({ selector: 'sp-paginador', templateUrl: './paginador.html' })
export class Paginador {
  readonly datos = input.required<Pagina<unknown>>();
  readonly cambio = output<number>();
}
