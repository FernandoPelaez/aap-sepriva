import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Api } from '@core/services/api';

// Información del usuario autenticado
export interface Perfil {
  id: number;
  nombreCompleto: string;
  nombreUsuario: string;
  correo: string;
  rol: string;
  permisos: string[];
  hoy: string;
}

@Injectable({
  providedIn: 'root'
})
export class Sesion {
  private readonly api = inject(Api);
  private readonly router = inject(Router);

  readonly perfil = signal<Perfil | null>(null);

  // Verifica los permisos del usuario
  permite = (...codigos: string[]) =>
    codigos.length === 0 ||
    codigos.some(c => this.perfil()?.permisos.includes(c));

  // Recupera una sesión existente
  async restaurar() {
    if (this.perfil()) {
      return true;
    }

    const perfil = await this.api.get<Perfil>('sesion');

    if (!perfil) {
      return false;
    }

    return this.activar(perfil);
  }

  // Autentica al usuario
  async entrar(nombreUsuario: string, clave: string) {
    if (await this.api.get<void>('sesion/csrf') === undefined) {
      return;
    }

    const perfil = await this.api.post<Perfil>('sesion/entrar', {
      nombreUsuario,
      clave
    });

    if (perfil && await this.activar(perfil)) {
      await this.router.navigateByUrl('/');
    }
  }

  // Establece el perfil de la sesión
  private async activar(perfil: Perfil) {
    if (await this.api.get<void>('sesion/csrf') === undefined) {
      return false;
    }

    this.perfil.set(perfil);

    return true;
  }

  // Finaliza la sesión en el servidor
  async salir() {
    if (await this.api.post<void>('sesion/salir') !== undefined) {
      this.cerrar();
    }
  }

  // Limpia la sesión local y redirige al acceso
  cerrar() {
    this.perfil.set(null);
    void this.router.navigateByUrl('/acceso');
  }
}