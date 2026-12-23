import { Component, inject, input, signal } from '@angular/core';
import { Api } from '@core/services/api';
import { prepararImagen } from '@shared/utilities/imagen';

@Component({ selector: 'sp-imagen', templateUrl: './imagen.html', styleUrl: './imagen.scss' })
export class Imagen {
  private readonly api = inject(Api);
  readonly ruta = input.required<string>();
  readonly titulo = input.required<string>();
  readonly existe = input(false);
  readonly editable = input(false);
  readonly version = signal(0);
  readonly ocupado = signal(false);

  async seleccionar(input: HTMLInputElement) {
    const archivo = input.files?.[0];
    if (!archivo) return;
    this.ocupado.set(true);
    try {
      const blob = await prepararImagen(archivo);
      if (await this.api.put('imagenes/' + this.ruta(), blob)) {
        this.version.set(Date.now());
        this.api.avisos.mostrar('Imagen guardada.');
      }
    } catch {
      this.api.avisos.mostrar('Selecciona una imagen JPG o PNG válida de hasta 5 MB.', true);
    } finally {
      input.value = '';
      this.ocupado.set(false);
    }
  }
}
