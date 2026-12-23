import { Component, inject, OnDestroy, signal } from '@angular/core';
import { Sesion } from '@core/auth/sesion';
import { Avisos } from '@core/services/avisos';
import { prepararImagen } from '@shared/utilities/imagen';

@Component({
  selector: 'sp-fotografia',
  templateUrl: './fotografia.html',
  styleUrl: './fotografia.scss'
})
export class Fotografia implements OnDestroy {
  private readonly avisos = inject(Avisos);
  readonly permitida = inject(Sesion).permite('expedientes.editar');
  readonly vista = signal('');
  readonly procesando = signal(false);
  imagen: Blob | null = null;
  private destruido = false;

  async seleccionar(campo: HTMLInputElement) {
    const archivo = campo.files?.[0];
    if (!archivo || !this.permitida || this.procesando()) {
      return;
    }

    campo.value = '';
    this.procesando.set(true);
    try {
      const imagen = await prepararImagen(archivo);
      if (!this.destruido) {
        this.quitar();
        this.imagen = imagen;
        this.vista.set(URL.createObjectURL(imagen));
      }
    } catch {
      this.avisos.mostrar('Selecciona una fotografía JPG o PNG válida de hasta 5 MB.', true);
    } finally {
      this.procesando.set(false);
    }
  }

  quitar() {
    if (this.vista()) {
      URL.revokeObjectURL(this.vista());
    }
    this.vista.set('');
    this.imagen = null;
  }

  ngOnDestroy() {
    this.destruido = true;
    this.quitar();
  }
}
