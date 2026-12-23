import { Component, input } from '@angular/core';

@Component({ selector: 'sp-icono', templateUrl: './icono.html' })
export class Icono {
  readonly nombre = input.required<string>();
  readonly trazos: Record<string, string> = {
    inicio: 'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
    empleados: 'M15 21v-2a5 5 0 0 0-5-5H7a5 5 0 0 0-5 5v2 M12.5 7a4 4 0 1 1-8 0 4 4 0 0 1 8 0 M16 3a4 4 0 0 1 0 8 M18 14q4 1 4 6',
    asistencias: 'M8 4H5a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6a2 2 0 0 0-2-2h-3 M8 2h8v5H8z M8 14l3 3 6-6',
    reportes: 'M3 3v18h18 M8 16v-5 M13 16V5 M18 16V9',
    usuarios: 'M12 2l9 4v6q-1 7-9 10Q4 19 3 12V6z M8 12l3 3 5-6',
    configuracion: 'M3 6h6 M13 6h8 M3 18h11 M18 18h3 M11 3v6 M16 15v6 M3 12h2 M9 12h12 M7 9v6',
    salir: 'M10 3H4v18h6 M10 12h12 M17 7l5 5-5 5',
    menu: 'M3 6h18 M3 12h18 M3 18h18',
    buscar: 'M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0 M15 15l6 6',
    mas: 'M5 12h14 M12 5v14',
    activo: 'M16 21v-2a5 5 0 0 0-5-5H8a5 5 0 0 0-5 5v2 M13.5 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0 M16 9l2 2 4-5',
    inactivo: 'M16 21v-2a5 5 0 0 0-5-5H8a5 5 0 0 0-5 5v2 M13.5 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0 M16 9h6',
    fecha: 'M3 5h18v16H3z M3 10h18 M8 3v4 M16 3v4',
    siguiente: 'M5 12h14 M13 6l6 6-6 6',
    cuenta: 'M16 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0 M4 21a8 7 0 0 1 16 0'
  };
}
