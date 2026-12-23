import { Component, inject, input, signal } from '@angular/core';
import { Api } from '@core/services/api';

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
      if (!['image/jpeg', 'image/png'].includes(archivo.type) || archivo.size > 5_242_880) throw new Error();
      const origen = await createImageBitmap(archivo);
      const escala = Math.min(1, 512 / Math.max(origen.width, origen.height));
      const canvas = document.createElement('canvas');
      canvas.width = Math.max(1, Math.round(origen.width * escala));
      canvas.height = Math.max(1, Math.round(origen.height * escala));
      canvas.getContext('2d')!.drawImage(origen, 0, 0, canvas.width, canvas.height);
      origen.close();
      const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/png'));
      if (!blob) throw new Error();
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
