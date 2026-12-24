import { Component, ElementRef, input, signal, viewChild } from '@angular/core';
import { Icono } from '../icono/icono';

@Component({
  selector: 'sp-menu', imports: [Icono], templateUrl: './menu.html', styleUrl: './menu.scss',
  host: { '(window:resize)': 'cerrar()', '(window:scroll)': 'cerrar()' }
})
export class Menu {
  private static consecutivo = 0;
  readonly id = 'acciones-' + ++Menu.consecutivo;
  readonly principal = input(false);
  readonly deshabilitado = input(false);
  readonly etiqueta = input('Más acciones');
  readonly texto = input('');
  readonly abierto = signal(false);
  private readonly panel = viewChild.required<ElementRef<HTMLElement>>('panel');
  private readonly boton = viewChild.required<ElementRef<HTMLButtonElement>>('boton');

  alternar(evento: Event) {
    evento.preventDefault();
    const p = this.panel().nativeElement;
    if (p.matches(':popover-open')) { this.cerrar(); return; }
    p.showPopover();
    this.abierto.set(true);
    const rect = this.boton().nativeElement.getBoundingClientRect();
    const y = rect.bottom + 5 + p.offsetHeight <= innerHeight - 8 ? rect.bottom + 5 : rect.top - p.offsetHeight - 5;
    p.style.top = Math.max(8, y) + 'px';
    p.style.left = Math.max(8, Math.min(rect.right - p.offsetWidth, innerWidth - p.offsetWidth - 8)) + 'px';
    this.opciones()[0]?.focus({ preventScroll: true });
  }

  cerrar() {
    const p = this.panel().nativeElement;
    if (p.matches(':popover-open')) p.hidePopover();
    this.abierto.set(false);
  }

  salir(e: FocusEvent) {
    if (e.relatedTarget instanceof Node && !this.panel().nativeElement.contains(e.relatedTarget)
        && e.relatedTarget !== this.boton().nativeElement) this.cerrar();
  }

  teclado(e: KeyboardEvent) {
    const items = this.opciones();
    const i = items.indexOf(e.target as HTMLElement);
    if (e.key === 'Escape') {
      e.preventDefault();
      this.cerrar();
      this.boton().nativeElement.focus();
    } else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault();
      items[(i + (e.key === 'ArrowDown' ? 1 : -1) + items.length) % items.length]?.focus();
    }
  }

  private opciones() {
    return Array.from(this.panel().nativeElement.querySelectorAll<HTMLElement>('a[href],button:enabled'));
  }
}
