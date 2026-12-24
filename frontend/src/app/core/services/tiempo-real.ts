import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { Sesion } from '@core/auth/sesion';

@Injectable()
export class TiempoReal {
  private readonly ciclo = inject(DestroyRef);
  readonly cambios = new Subject<void>();
  readonly conectado = signal(false);

  constructor() {
    if (inject(Sesion).permite('whatsapp.consultar')) void this.conectar();
  }

  private async conectar() {
    const { HubConnectionBuilder, HttpTransportType, LogLevel } = await import('@microsoft/signalr');
    if (this.ciclo.destroyed) return;
    const enlace = new HubConnectionBuilder()
      .withUrl('/api/whatsapp/tiempo-real', { skipNegotiation: true, transport: HttpTransportType.WebSockets })
      .configureLogging(LogLevel.None).withAutomaticReconnect([0, 2500, 8000, 15000]).build();
    let reintento = 0;
    const recuperar = () => {
      this.conectado.set(true);
      this.cambios.next();
    };
    const esperar = () => {
      this.conectado.set(false);
      if (this.ciclo.destroyed) return;
      this.cambios.next();
      window.clearTimeout(reintento);
      reintento = window.setTimeout(iniciar, 30000);
    };
    const iniciar = () => { void enlace.start().then(recuperar, esperar); };
    enlace.on('Actualizar', () => this.cambios.next());
    enlace.onreconnected(recuperar);
    enlace.onreconnecting(() => this.conectado.set(false));
    enlace.onclose(esperar);
    this.ciclo.onDestroy(() => {
      window.clearTimeout(reintento);
      this.cambios.complete();
      void enlace.stop();
    });
    iniciar();
  }
}
