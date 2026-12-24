import { inject, signal } from '@angular/core';
import { Api } from '@core/services/api';

export abstract class Catalogo<T extends { id: number; activo: boolean }> {
  protected readonly api = inject(Api);
  readonly items = signal<T[]>([]);
  readonly ocupado = signal(false);

  protected constructor(private ruta: string) { void this.cargar(); }

  actualizar = () => this.cargar();

  protected async cargar() {
    const items = await this.api.get<T[]>('catalogos/' + this.ruta);
    if (items) this.items.set(items);
  }

  protected async agregar(dto: unknown) {
    if (this.ocupado()) return false;
    this.ocupado.set(true);
    const id = await this.api.post('catalogos/' + this.ruta, dto);
    if (id) {
      this.api.avisos.mostrar('Registro guardado.');
      await this.cargar();
    }
    this.ocupado.set(false);
    return !!id;
  }

  async cambiar(item: T) {
    if (this.ocupado() || (item.activo && !confirm('¿Desactivar el registro seleccionado?'))) return;
    this.ocupado.set(true);
    if (await this.api.put('catalogos/' + this.ruta + '/' + item.id, { activo: !item.activo })) {
      this.api.avisos.mostrar('Estado actualizado.');
      await this.cargar();
    }
    this.ocupado.set(false);
  }
}
