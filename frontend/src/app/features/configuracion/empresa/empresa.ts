import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '@core/services/api';
import { Imagen } from '@shared/components/imagen/imagen';

interface Datos {
  nombre: string;
  rfc: string | null;
  domicilio: string | null;
  telefono: string | null;
  correo: string | null;
  tieneLogotipo: boolean;
}

@Component({ selector: 'sp-empresa', imports: [FormsModule, Imagen], templateUrl: './empresa.html' })
export class Empresa {
  private readonly api = inject(Api);
  readonly datos = signal<Datos | undefined>(undefined);

  constructor() { void this.api.get<Datos>('empresa').then(e => this.datos.set(e)); }

  async guardar(e: Datos) {
    const dto = { ...e, correo: e.correo || null, rfc: e.rfc?.toUpperCase() || null };
    if (await this.api.put('empresa', dto)) this.api.avisos.mostrar('Empresa actualizada.');
  }
}
