import { Actualizar } from '@shared/components/actualizar/actualizar';
import { Visor } from '@shared/components/visor/visor';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { Rol, Usuario } from '../modelos';

@Component({ selector: 'sp-cuentas', imports: [Actualizar, Visor, FormsModule], templateUrl: './cuentas.html' })
export class Cuentas {
  private readonly api = inject(Api);
  readonly actual = inject(Sesion).perfil()!.id;
  readonly usuarios = signal<Usuario[]>([]);
  readonly roles = signal<Rol[]>([]);
  readonly ocupado = signal(false);
  crear = false;
  nombreCompleto = '';
  nombreUsuario = '';
  correo = '';
  clave = '';
  rolId: number | null = null;

  constructor() {
    void this.actualizar();
  }

  actualizar = async () => {
    await Promise.all([this.cargar(), this.api.get<Rol[]>('roles').then(r => { if (r) this.roles.set(r); })]);
  };

  async cargar() { this.usuarios.set(await this.api.get<Usuario[]>('usuarios') ?? []); }

  limpiar() {
    this.nombreCompleto = this.nombreUsuario = this.correo = this.clave = '';
    this.rolId = null;
    this.crear = false;
  }

  async registrar() {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    const id = await this.api.post('usuarios', {
      cuenta: { nombreUsuario: this.nombreUsuario, correo: this.correo },
      nombreCompleto: this.nombreCompleto, clave: this.clave, rolId: this.rolId
    });
    if (id) {
      this.limpiar();
      this.api.avisos.mostrar('Usuario registrado.');
      await this.cargar();
    }
    this.ocupado.set(false);
  }

  async cambiar(u: Usuario, rolId?: number) {
    const accion = rolId ? 'cambiar el rol de' : u.activo ? 'desactivar a' : 'activar a';
    if (confirm('¿Confirmas ' + accion + ' ' + u.nombreUsuario + '?')) {
      const path = 'usuarios/' + u.id + (rolId ? '/rol' : '/estado');
      if (await this.api.put(path, rolId ? { rolId } : { activo: !u.activo }))
        this.api.avisos.mostrar('Acceso actualizado.');
    }
    await this.cargar();
  }
}
