import { Component, input, output } from '@angular/core';
import { Pagina, Presencia } from '@shared/models/comunes';
import { fecha } from '@shared/utilities/fechas';
import { Menu } from '../menu/menu';
import { Paginador } from '../paginador/paginador';

@Component({
  selector: 'sp-lista-asistencia',
  imports: [Paginador, Menu],
  templateUrl: './lista-asistencia.html',
  styleUrl: './lista-asistencia.scss'
})
export class ListaAsistencia {
  readonly datos = input.required<Pagina<Presencia>>();
  readonly editable = input(false);
  readonly faltas = input(false);
  readonly reanudable = input(false);
  readonly continuar = output<Presencia>();
  readonly corregir = output<Presencia>();
  readonly pagina = output<number>();
  readonly fecha = fecha;
}
