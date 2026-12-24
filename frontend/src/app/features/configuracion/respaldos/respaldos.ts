import { Actualizar } from '@shared/components/actualizar/actualizar';
import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';

interface Respaldo {
  id: string;
  estado: string;
  inicio: string | null;
}

@Component({
  selector: 'sp-respaldos',
  imports: [Actualizar, DatePipe],
  templateUrl: './respaldos.html'
})
export class Respaldos {
  private readonly api = inject(Api);
  readonly permite = inject(Sesion).permite;
  readonly historial = signal<Respaldo[] | undefined>(undefined);
  readonly ocupado = signal(false);

  constructor() {
    if (this.permite('respaldos.consultar')) {
      void this.consultar();
    }
  }

  actualizar = () => this.consultar();

  async consultar() {
    this.ocupado.set(true);
    this.historial.set(await this.api.get<Respaldo[]>('respaldos'));
    this.ocupado.set(false);
  }

  async solicitar() {
    if (this.ocupado() || !window.confirm('¿Solicitar un nuevo respaldo?')) {
      return;
    }

    this.ocupado.set(true);
    const respuesta = await this.api.post<{ id: string }>('respaldos');
    this.ocupado.set(false);

    if (respuesta) {
      this.api.avisos.mostrar('Solicitud de respaldo aceptada.');
      if (this.permite('respaldos.consultar')) {
        await this.consultar();
      }
    }
  }
}
