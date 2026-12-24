import { Component, input } from '@angular/core';

@Component({ selector: 'sp-icono', templateUrl: './icono.html' })
export class Icono {
  readonly nombre = input.required<string>();
  readonly trazos: Record<string, string> = {
    ojo: 'M2 12q10-16 20 0Q12 28 2 12Z M15 12a3 3 0 1 1-6 0 3 3 0 0 1 6 0',
    ocultar: 'M3 3l18 18 M10 5q7-1 12 7l-3 4 M14 19Q7 20 2 12l3-4 M9 9a4 4 0 0 0 6 6',
    opciones: 'M12 4a1.1 1.1 0 1 1 0 2.2A1.1 1.1 0 1 1 12 4 M12 11a1.1 1.1 0 1 1 0 2.2A1.1 1.1 0 1 1 12 11 M12 18a1.1 1.1 0 1 1 0 2.2A1.1 1.1 0 1 1 12 18',
    actualizar: 'M4 10a8 8 0 0 1 13-4l3 3 M20 4v5h-5 M20 14a8 8 0 0 1-13 4l-3-3 M4 20v-5h5',
    campana: 'M6 10a6 6 0 0 1 12 0q0 5 3 7H3q3-2 3-7M10 20q2 3 4 0M12 4V2',
    enviar: 'M3 3l18 9-18 9 3-9zM6 12h15',
    adjuntar: 'M20 11l-9 9a6 6 0 0 1-8-8l10-9a4 4 0 0 1 6 6L9 18a2 2 0 0 1-3-3l9-8',
    archivo: 'M5 2h9l5 5v15H5z M14 2v6h5 M8 12h8 M8 16h6',
    volver: 'M20 12H4l7-7 M4 12l7 7',
    cerrar: 'M6 6l12 12M6 18L18 6',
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
