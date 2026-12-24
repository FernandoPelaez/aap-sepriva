import { Visor } from '@shared/components/visor/visor';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';

@Component({ selector: 'sp-cuenta', imports: [Visor, FormsModule], templateUrl: './cuenta.html' })
export class Cuenta {
  private readonly api = inject(Api);
  private readonly sesion = inject(Sesion);
  readonly perfil = this.sesion.perfil()!;
  readonly ocupado = signal(false);
  nombreUsuario = this.perfil.nombreUsuario;
  correo = this.perfil.correo;
  actual = '';
  nueva = '';
  repetir = '';

  async guardar(clave: boolean) {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    const result = clave
      ? await this.api.put<void>('sesion/clave', { actual: this.actual, nueva: this.nueva })
      : await this.api.put<void>('sesion/cuenta', { nombreUsuario: this.nombreUsuario, correo: this.correo });
    this.ocupado.set(false);
    if (result !== undefined) {
      this.api.avisos.mostrar('Cambio guardado. Inicia sesión de nuevo.');
      this.sesion.cerrar();
    }
  }
}
