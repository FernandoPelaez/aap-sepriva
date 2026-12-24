import { Visor } from '@shared/components/visor/visor';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Sesion } from './sesion';

@Component({
  selector: 'sp-acceso',
  imports: [Visor, FormsModule],
  templateUrl: './acceso.html',
  styleUrl: './acceso.scss'
})
export class Acceso {
  private readonly sesion = inject(Sesion);

  // Estado y credenciales del formulario
  readonly enviando = signal(false);
  nombre = '';
  clave = '';

  constructor() {
    this.sesion.perfil.set(null);
  }

  // Procesa la solicitud de autenticación
  async enviar() {
    if (this.enviando()) {
      return;
    }

    this.enviando.set(true);

    await this.sesion.entrar(this.nombre.trim(), this.clave);

    this.clave = '';
    this.enviando.set(false);
  }
}