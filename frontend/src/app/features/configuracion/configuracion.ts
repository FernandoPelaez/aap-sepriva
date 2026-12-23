import { Component, inject } from '@angular/core';
import { Sesion } from '@core/auth/sesion';
import { Empresa } from './empresa/empresa';
import { Servicios } from './servicios/servicios';
import { Supervisores } from './supervisores/supervisores';
import { Respaldos } from './respaldos/respaldos';

@Component({
  selector: 'sp-configuracion', imports: [Empresa, Servicios, Supervisores, Respaldos],
  templateUrl: './configuracion.html'
})
export class Configuracion {
  private readonly permite = inject(Sesion).permite;
  readonly secciones = [
    { titulo: 'Empresa', visible: this.permite('empresa.gestionar') },
    { titulo: 'Servicios', visible: this.permite('servicios.gestionar') },
    { titulo: 'Supervisores', visible: this.permite('supervisores.gestionar') },
    { titulo: 'Respaldos', visible: this.permite('respaldos.consultar', 'respaldos.generar') }
  ].filter(s => s.visible);
  actual = this.secciones[0]?.titulo;
}
