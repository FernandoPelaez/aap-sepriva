import { afterNextRender, Component, ElementRef, input, output, signal, viewChild } from '@angular/core';
import { Buscador } from '@shared/components/buscador/buscador';
import { Icono } from '@shared/components/icono/icono';
import { EstadoAsistencia, Persona } from '@shared/models/comunes';
import { Grupo, Marca } from './lista-captura';

@Component({
  selector: 'sp-seccion-servicio',
  imports: [Buscador, Icono],
  templateUrl: './seccion-servicio.html',
  styleUrl: './seccion-servicio.scss'
})
export class SeccionServicio {
  readonly grupo = input.required<Grupo>();
  readonly dia = input.required<string>();
  readonly ocupado = input.required<boolean>();
  readonly marcar = output<Marca>();
  readonly retirar = output<void>();
  readonly accion = signal<EstadoAsistencia | null>(null);
  private readonly titulo = viewChild.required<ElementRef<HTMLElement>>('titulo');

  constructor() {
    afterNextRender(() => {
      if (!this.grupo().empleados.length) this.titulo().nativeElement.focus();
    });
  }

  elegir(persona: Persona) {
    const estado = this.accion();
    if (!estado || this.ocupado()) return;
    this.marcar.emit({ servicio: this.grupo().servicio, persona, estado });
  }
}
