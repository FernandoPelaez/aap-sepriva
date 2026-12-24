import { Component, inject, signal } from '@angular/core';
import { Api } from '@core/services/api';
import { Actualizar } from '@shared/components/actualizar/actualizar';

interface Estado { configurada: boolean; disponible: boolean; numero: string | null; detalle: string }

@Component({ selector: 'sp-integracion', imports: [Actualizar], templateUrl: './integracion.html' })
export class Integracion {
  private readonly api = inject(Api);
  readonly estado = signal<Estado | undefined>(undefined);
  readonly cargando = signal(false);

  constructor() { void this.actualizar(); }

  actualizar = async () => {
    if (this.cargando()) return;
    this.cargando.set(true);
    this.estado.set(await this.api.get<Estado>('whatsapp/configuracion'));
    this.cargando.set(false);
  };
}
