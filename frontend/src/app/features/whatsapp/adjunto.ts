import { Component, DestroyRef, inject, input, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { Sesion } from '@core/auth/sesion';
import { Menu } from '@shared/components/menu/menu';
import { Icono } from '@shared/components/icono/icono';
import { Medio } from './modelos';

@Component({
  selector: 'sp-adjunto', imports: [Menu, Icono], templateUrl: './adjunto.html', styleUrl: './adjunto.scss'
})
export class Adjunto {
  private readonly http = inject(HttpClient);
  private readonly vida = inject(DestroyRef);
  readonly permitido = inject(Sesion).permite('whatsapp.archivos');
  readonly medio = input.required<Medio>();
  readonly url = signal('');
  readonly cargando = signal(false);
  readonly error = signal(false);

  constructor() {
    this.vida.onDestroy(() => this.ocultar());
  }

  ocultar() {
    if (this.url()) URL.revokeObjectURL(this.url());
    this.url.set('');
  }

  async ver() {
    if (this.cargando() || !this.permitido) return;
    this.error.set(false);
    this.cargando.set(true);
    try {
      const blob = await firstValueFrom(this.http.get('/api/whatsapp/archivos/' + this.medio().id,
        { responseType: 'blob' }));
      if (!this.vida.destroyed) this.url.set(URL.createObjectURL(blob));
    } catch { this.error.set(true); }
    finally { this.cargando.set(false); }
  }
}
