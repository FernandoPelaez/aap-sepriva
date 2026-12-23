import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Servicio } from '@shared/models/comunes';
import { Catalogo } from '../catalogo';

@Component({ selector: 'sp-servicios', imports: [FormsModule], templateUrl: './servicios.html' })
export class Servicios extends Catalogo<Servicio> {
  clave = '';
  nombre = '';
  tipo = '';

  constructor() { super('servicios'); }

  async crear() {
    if (await this.agregar({ clave: this.clave, nombre: this.nombre, tipo: this.tipo }))
      this.clave = this.nombre = this.tipo = '';
  }
}
