import { Component, inject } from '@angular/core';
import { Sesion } from '@core/auth/sesion';
import { Cuentas } from './cuentas/cuentas';
import { Roles } from './roles/roles';
import { Auditoria } from './auditoria/auditoria';

@Component({
  selector: 'sp-usuarios', imports: [Cuentas, Roles, Auditoria],
  templateUrl: './usuarios.html'
})
export class Usuarios {
  private readonly permite = inject(Sesion).permite;
  readonly secciones = [
    { titulo: 'Usuarios', visible: this.permite('usuarios.gestionar') },
    { titulo: 'Roles y permisos', visible: this.permite('roles.gestionar') },
    { titulo: 'Auditoría', visible: this.permite('auditoria.consultar') }
  ].filter(s => s.visible);
  actual = this.secciones[0]?.titulo;
}
