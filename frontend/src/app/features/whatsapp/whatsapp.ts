import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { auditTime } from 'rxjs';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { TiempoReal } from '@core/services/tiempo-real';
import { Documentos } from '@core/services/documentos';
import { Pagina } from '@shared/models/comunes';
import { Icono } from '@shared/components/icono/icono';
import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Menu } from '@shared/components/menu/menu';
import { Paginador } from '@shared/components/paginador/paginador';
import { Adjunto } from './adjunto';
import { Redaccion } from './redaccion';
import { Chat, Listado, Mensaje, estados } from './modelos';

@Component({
  selector: 'sp-whatsapp', templateUrl: './whatsapp.html', styleUrl: './whatsapp.scss',
  imports: [FormsModule, Actualizar, DatePipe, Icono, Menu, Paginador, Adjunto, Redaccion],
  host: { '(document:visibilitychange)': 'alVolver()' }
})
export class WhatsApp {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly editor = viewChild(Redaccion);
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');
  readonly canal = inject(TiempoReal);
  readonly puedeEnviar = inject(Sesion).permite('whatsapp.enviar');
  readonly adjunto = signal(inject(Documentos).retirar() ?? null);
  readonly estados = estados;
  readonly datos = signal<Listado | undefined>(undefined);
  readonly chat = signal<Chat | undefined>(undefined);
  readonly mensajes = signal<Pagina<Mensaje> | undefined>(undefined);
  readonly cargando = signal(false);
  readonly buscar = signal('');
  private filtro = '';
  private pagina = 1;
  private historial = 1;
  private seleccionado = 0;
  private repetir = false;
  private ultimoLeido = 0;

  constructor() {
    inject(ActivatedRoute).queryParamMap.pipe(takeUntilDestroyed()).subscribe(filtros => {
      const id = Number(filtros.get('conversacion')) || 0;
      if (id !== this.seleccionado && this.seleccionado) {
        if (this.editor()?.ocupado() || ((this.editor()?.texto() || this.adjunto())
            && !confirm('¿Descartar el borrador de esta conversación?'))) {
          this.abrir(this.seleccionado);
          return;
        }
        this.adjunto.set(null);
      }
      if (id && id === this.seleccionado) return;
      this.seleccionado = id;
      this.ultimoLeido = 0;
      this.historial = 1;
      this.chat.set(undefined);
      this.mensajes.set(undefined);
      void this.actualizar();
    });
    this.canal.cambios.pipe(auditTime(350), takeUntilDestroyed()).subscribe(() => this.actualizar());
  }

  alVolver() {
    if (!document.hidden) void this.actualizar();
  }

  abrir(id = 0) {
    void this.router.navigate(['/whatsapp'], { queryParams: { conversacion: id || null } });
  }

  consultar(pagina = 1) {
    this.pagina = pagina;
    this.filtro = this.buscar().trim().replace(/^\+(?=\d)/, '');
    void this.actualizar();
  }

  mover(pagina: number) {
    this.historial = pagina;
    void this.actualizar();
  }

  actualizar = async () => {
    if (this.cargando()) { this.repetir = true; return; }
    this.cargando.set(true);
    try {
      const id = this.seleccionado;
      const pagina = this.historial;
      const r = await this.api.get<Listado>('whatsapp/conversaciones', { buscar: this.filtro, pagina: this.pagina });
      if (!r || id !== this.seleccionado) return;
      if (!r.datos.items.length && this.pagina > 1 && r.datos.total <= (this.pagina - 1) * r.datos.tamano) {
        this.pagina = Math.max(1, Math.ceil(r.datos.total / r.datos.tamano));
        this.repetir = true;
        return;
      }
      this.datos.set(r);
      if (!id) return;
      const chat = r.datos.items.find(c => c.id === id)
        ?? (await this.api.get<Listado>('whatsapp/conversaciones', { id }))?.datos.items[0];
      if (this.seleccionado !== id) return;
      if (!chat) { this.abrir(); return; }
      this.chat.set(chat);
      const datos = await this.api.get<Pagina<Mensaje>>('whatsapp/conversaciones/' + id, { pagina });
      if (!datos || this.seleccionado !== id || this.historial !== pagina) return;
      const previo = this.panel()?.nativeElement;
      const bajar = this.mensajes()?.pagina !== pagina || !previo ||
        previo.scrollHeight - previo.scrollTop - previo.clientHeight < 100;
      this.mensajes.set({ ...datos, items: datos.items.reverse() });
      if (bajar) requestAnimationFrame(() => {
        const panel = this.panel()?.nativeElement;
        if (panel) panel.scrollTop = panel.scrollHeight;
      });
      if (!document.hidden && pagina === 1 && chat.pendientes && datos.items.length) {
        const hasta = Math.max(...datos.items.map(m => m.id));
        if (hasta > this.ultimoLeido && await this.api.post<void>('whatsapp/conversaciones/' + id +
          '/leer?hasta=' + hasta) !== undefined && this.seleccionado === id) {
          this.ultimoLeido = hasta;
          this.datos.set({ ...r, datos: { ...r.datos, items: r.datos.items.map(c =>
            c.id === id ? { ...c, pendientes: 0 } : c) } });
        }
      }
    } finally {
      this.cargando.set(false);
      if (this.repetir) {
        this.repetir = false;
        void this.actualizar();
      }
    }
  };
}
