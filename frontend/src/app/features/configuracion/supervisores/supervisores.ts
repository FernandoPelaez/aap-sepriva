import { Component } from '@angular/core';
import { Supervisor, Persona } from '@shared/models/comunes';
import { Buscador } from '@shared/components/buscador/buscador';
import { hoy } from '@shared/utilities/fechas';
import { Catalogo } from '../catalogo';

@Component({ selector: 'sp-supervisores', imports: [Buscador], templateUrl: './supervisores.html' })
export class Supervisores extends Catalogo<Supervisor> {
  readonly dia = hoy();
  constructor() { super('supervisores'); }

  vincular(p: Persona) {
    if (confirm('¿Vincular como supervisor a ' + p.nombreCompleto + '?'))
      void this.agregar({ empleadoId: p.id });
  }
}
