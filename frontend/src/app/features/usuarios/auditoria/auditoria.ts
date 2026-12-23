import { Component, inject, signal } from '@angular/core';
import { Api } from '@core/services/api';
import { Pagina } from '@shared/models/comunes';
import { Paginador } from '@shared/components/paginador/paginador';

interface Evento {
  id: number;
  usuarioId: number | null;
  accion: string;
  entidad: string;
  entidadId: string | null;
  fecha: string;
  detalle: string | null;
}

@Component({ selector: 'sp-auditoria', imports: [Paginador], templateUrl: './auditoria.html' })
export class Auditoria {
  private readonly api = inject(Api);
  readonly datos = signal<Pagina<Evento> | undefined>(undefined);
  readonly formato = new Intl.DateTimeFormat('es-MX', {
    dateStyle: 'short', timeStyle: 'medium', timeZone: 'America/Mazatlan'
  });

  constructor() { void this.cargar(); }

  fecha(valor: string) { return this.formato.format(new Date(valor)); }

  async cargar(pagina = 1) {
    this.datos.set(await this.api.get<Pagina<Evento>>('auditoria', { pagina }));
  }
}
