import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Api } from '@core/services/api';
import { Sesion } from '@core/auth/sesion';
import { hoy } from '@shared/utilities/fechas';
import { Datos, Detalle } from '../expedientes/expediente.model';

@Component({
  selector: 'sp-formulario', imports: [FormsModule, RouterLink],
  templateUrl: './formulario.html'
})
export class Formulario {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly sesion = inject(Sesion);
  readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id');
  readonly listo = signal(!this.id);
  readonly ocupado = signal(false);
  readonly hoy = hoy();
  numeroEmpleado = '';
  fechaIngreso = '';
  datos: Datos = {
    nombreCompleto: '', curp: null, rfc: null, nss: null, fechaNacimiento: null,
    domicilio: null, telefono: null, contactoEmergencia: null
  };

  constructor() {
    if (this.id) void this.cargar();
  }

  private async cargar() {
    const e = await this.api.get<Detalle>('empleados/' + this.id);
    if (!e) return;
    this.numeroEmpleado = e.numeroEmpleado;
    this.datos = e.datos;
    this.listo.set(true);
  }

  async guardar() {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    const datos = { ...this.datos, fechaNacimiento: this.datos.fechaNacimiento || null };
    const id = this.id ? await this.api.put('empleados/' + this.id, datos)
      : await this.api.post('empleados', { datos, numeroEmpleado: this.numeroEmpleado, fechaIngreso: this.fechaIngreso });
    this.ocupado.set(false);
    if (id) {
      this.api.avisos.mostrar(this.id ? 'Expediente actualizado.' : 'Empleado registrado.');
      void this.router.navigateByUrl(this.sesion.permite('expedientes.consultar') ? '/expedientes/' + id : '/empleados');
    }
  }
}
