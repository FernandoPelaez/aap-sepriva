import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { auditTime } from 'rxjs';
import { TiempoReal } from '@core/services/tiempo-real';
import { Api } from '@core/services/api';
import { Icono } from '@shared/components/icono/icono';
import { Paginador } from '@shared/components/paginador/paginador';
import type { Aviso, Bandeja } from '../../features/whatsapp/modelos';

@Component({ selector: 'sp-campana', imports: [Icono, DatePipe, Paginador], templateUrl: './campana.html', styleUrl: './campana.scss' })
export class Campana {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly panel = viewChild.required<ElementRef<HTMLElement>>('panel');
  readonly datos = signal<Bandeja | undefined>(undefined);
  readonly ocupado = signal(false);
  readonly abierta = signal(false);
  private turno = 0;

  constructor() {
    inject(TiempoReal).cambios.pipe(auditTime(250), takeUntilDestroyed()).subscribe(() => this.cargar(this.datos()?.avisos.pagina));
    void this.cargar();
  }

  async cargar(pagina = 1) {
    const turno = ++this.turno;
    const datos = await this.api.get<Bandeja>('whatsapp/avisos', { pagina });
    if (turno === this.turno) this.datos.set(datos);
  }

  async leer(aviso?: Aviso) {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    const ruta = 'whatsapp/avisos/leer' + (aviso ? '?id=' + aviso.id : '');
    await this.api.post<void>(ruta);
    await this.cargar(this.datos()?.avisos.pagina);
    this.ocupado.set(false);
  }

  abrir(aviso: Aviso) {
    this.panel().nativeElement.hidePopover();
    if (!aviso.leido) void this.leer(aviso);
    void this.router.navigate(['/whatsapp'], { queryParams: { conversacion: aviso.conversacionId } });
  }
}
