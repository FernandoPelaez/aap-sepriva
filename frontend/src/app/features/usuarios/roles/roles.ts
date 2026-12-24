import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '@core/services/api';
import { Sesion } from '@core/auth/sesion';
import { Rol } from '../modelos';

@Component({ selector: 'sp-roles', imports: [Actualizar, FormsModule], templateUrl: './roles.html', styleUrl: './roles.scss' })
export class Roles {
  private readonly api = inject(Api);
  readonly actual = inject(Sesion).perfil()!.rol;
  readonly roles = signal<Rol[]>([]);
  readonly catalogo = signal<[string, string][]>([]);
  editando = false;
  id?: number;
  nombre = '';
  permisos = new Set<string>();

  constructor() {
    void this.cargar();
    void this.api.get<Record<string, string>>('roles/permisos').then(r => this.catalogo.set(Object.entries(r ?? {})));
  }

  actualizar = () => this.cargar();

  async cargar() { this.roles.set(await this.api.get<Rol[]>('roles') ?? []); }

  editar(rol?: Rol) {
    this.id = rol?.id;
    this.nombre = rol?.nombre ?? '';
    this.permisos = new Set(rol?.permisos ?? []);
    this.editando = true;
  }

  alternar(codigo: string) {
    if (this.permisos.has(codigo)) this.permisos.delete(codigo);
    else this.permisos.add(codigo);
  }

  async guardar() {
    if (!confirm('¿Guardar los permisos seleccionados para este rol?')) return;
    const dto = { nombre: this.nombre, permisos: [...this.permisos] };
    const id = this.id ? await this.api.put('roles/' + this.id, dto) : await this.api.post('roles', dto);
    if (id) {
      this.editando = false;
      this.api.avisos.mostrar('Rol actualizado.');
      await this.cargar();
    }
  }
}
