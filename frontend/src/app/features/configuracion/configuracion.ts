import { Integracion } from './whatsapp/integracion';
import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Sesion } from '@core/auth/sesion';
import { Empresa } from './empresa/empresa';
import { Servicios } from './servicios/servicios';
import { Supervisores } from './supervisores/supervisores';
import { Respaldos } from './respaldos/respaldos';

@Component({
  selector: 'sp-configuracion', imports: [Empresa, Servicios, Supervisores, Respaldos, Integracion],
  templateUrl: './configuracion.html'
})
export class Configuracion {
  private readonly permite = inject(Sesion).permite;
  readonly secciones = [
    { titulo: 'Empresa', visible: this.permite('empresa.gestionar') },
    { titulo: 'Servicios', visible: this.permite('servicios.gestionar') },
    { titulo: 'Supervisores', visible: this.permite('supervisores.gestionar') },
    { titulo: 'WhatsApp', visible: this.permite('whatsapp.configurar') },
    { titulo: 'Respaldos', visible: this.permite('respaldos.consultar', 'respaldos.generar') }
  ].filter(s => s.visible);
  private readonly solicitada = inject(ActivatedRoute).snapshot.queryParamMap.get('seccion');
  actual = this.secciones.find(s => s.titulo === this.solicitada)?.titulo ?? this.secciones[0]?.titulo;
}
