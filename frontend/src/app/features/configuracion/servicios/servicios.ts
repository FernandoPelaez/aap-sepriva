import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Servicio } from '@shared/models/comunes';
import { Catalogo } from '../catalogo';

@Component({ selector: 'sp-servicios', imports: [Actualizar, FormsModule], templateUrl: './servicios.html' })
export class Servicios extends Catalogo<Servicio> {
  clave = '';
  nombre = '';

  constructor() { super('servicios'); }

  async crear(tipo: Servicio['tipo'] = 'permanente') {
    if (await this.agregar({ clave: this.clave, nombre: this.nombre, tipo }))
      this.clave = this.nombre = '';
  }
}
