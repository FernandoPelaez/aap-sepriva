import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component, signal } from '@angular/core';
import { Supervisor, Persona } from '@shared/models/comunes';
import { Buscador } from '@shared/components/buscador/buscador';
import { Catalogo } from '../catalogo';

@Component({ selector: 'sp-supervisores', imports: [Actualizar, Buscador], templateUrl: './supervisores.html' })
export class Supervisores extends Catalogo<Supervisor> {
  readonly buscando = signal(false);
  constructor() { super('supervisores'); }

  async vincular(p: Persona) {
    if (confirm('¿Vincular como supervisor a ' + p.nombreCompleto + '?')
        && await this.agregar({ empleadoId: p.id })) this.buscando.set(false);
  }
}
