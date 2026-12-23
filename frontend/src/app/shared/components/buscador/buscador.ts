import { afterRenderEffect, Component, ElementRef, inject, input, OnChanges, OnDestroy, output, signal, viewChild } from '@angular/core';
import { Api } from '@core/services/api';
import { Persona } from '@shared/models/comunes';

@Component({ selector: 'sp-buscador', templateUrl: './buscador.html', styleUrl: './buscador.scss' })
export class Buscador implements OnChanges, OnDestroy {
  private readonly api = inject(Api);
  readonly dia = input('');
  readonly candidatos = input(false);
  readonly peligro = input(false);
  readonly buscando = signal(false);
  readonly etiqueta = input('Buscar por nombre o número');
  readonly accion = input('');
  readonly contexto = input('');
  readonly bloqueado = input(false);
  readonly elegir = output<Persona>();
  readonly opciones = signal<Persona[] | null>(null);
  readonly texto = signal('');
  private turno = 0;
  private timer = 0;
  private readonly campo = viewChild.required<ElementRef<HTMLInputElement>>('campo');

  constructor() {
    afterRenderEffect(() => {
      if (this.contexto() || this.candidatos()) this.campo().nativeElement.focus();
    });
  }

  buscar(valor: string) {
    this.limpiar();
    this.texto.set(valor);
    const numero = /^[0-9]$/.test(valor.trim());
    if (valor.trim().length < 2 && !(numero && (this.dia() || this.candidatos()))) return;
    const turno = this.turno;
    this.buscando.set(true);
    this.timer = window.setTimeout(async () => {
      const ruta = this.candidatos() ? 'catalogos/candidatos'
        : this.dia() ? 'asistencias/personas' : 'reportes/personas';
      const rows = await this.api.get<Persona[]>(ruta, { nombre: valor, fecha: this.dia() });
      if (turno !== this.turno) return;
      this.buscando.set(false);
      if (rows) this.opciones.set(rows);
    }, 250);
  }

  seleccionar(p: Persona) {
    if (this.bloqueado()) return;
    this.limpiar();
    this.elegir.emit(p);
  }

  limpiar() {
    this.turno++;
    this.buscando.set(false);
    window.clearTimeout(this.timer);
    this.texto.set('');
    this.opciones.set(null);
  }

  ngOnChanges() { this.limpiar(); }
  ngOnDestroy() { this.limpiar(); }
}
