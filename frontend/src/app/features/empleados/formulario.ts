import { Component, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Api } from '@core/services/api';
import { Sesion } from '@core/auth/sesion';
import { Icono } from '@shared/components/icono/icono';
import { hoy } from '@shared/utilities/fechas';
import { Datos, Detalle } from '../expedientes/expediente.model';
import { Domicilio } from './domicilio';
import { Fotografia } from './fotografia';

@Component({
  selector: 'sp-formulario',
  imports: [FormsModule, RouterLink, Domicilio, Fotografia, Icono],
  templateUrl: './formulario.html',
  styleUrl: './formulario.scss'
})
export class Formulario {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly sesion = inject(Sesion);

  readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id');
  readonly foto = viewChild(Fotografia);
  readonly domicilio = viewChild(Domicilio);
  readonly listo = signal(!this.id);
  readonly ocupado = signal(false);
  readonly paso = signal(1);
  readonly hoy = hoy();
  readonly destino = this.id ? '/expedientes/' + this.id : '/empleados';

  numeroEmpleado = '';
  fechaIngreso = '';
  datos: Datos = {
    nombreCompleto: '',
    curp: null,
    rfc: null,
    nss: null,
    fechaNacimiento: null,
    domicilio: null,
    telefono: null,
    contactoEmergencia: null
  };

  constructor() {
    if (this.id) {
      void this.cargar();
    }
  }

  private async cargar() {
    const expediente = await this.api.get<Detalle>('empleados/' + this.id);
    if (expediente) {
      this.numeroEmpleado = expediente.numeroEmpleado;
      this.datos = expediente.datos;
      this.listo.set(true);
    }
  }

  private validarPersonales() {
    const limpiar = (valor: string | null) => valor?.trim()
      ? valor.replace(/[\s-]/g, '').toUpperCase()
      : null;
    const { curp, rfc, nss, fechaNacimiento } = this.datos;
    const formatos: [string, string | null, RegExp][] = [
      ['CURP', limpiar(curp), /^[A-Z]{4}[0-9]{6}[A-Z]{6}[A-Z0-9][0-9]$/],
      ['RFC', limpiar(rfc), /^[A-ZÑ&]{4}[0-9]{6}[A-Z0-9]{3}$/],
      ['NSS', limpiar(nss), /^[0-9]{11}$/]
    ];

    if (!this.numeroEmpleado.trim() || !this.datos.nombreCompleto.trim()) {
      return 'Ingresa el número y el nombre del empleado.';
    }

    for (const [campo, valor, patron] of formatos) {
      if (valor !== null && !patron.test(valor)) {
        return 'Revisa el formato del ' + campo + '.';
      }
    }

    if (fechaNacimiento && fechaNacimiento >= this.hoy) {
      return 'La fecha de nacimiento debe ser anterior a hoy.';
    }
    return null;
  }

  cambiarPaso(paso: number) {
    this.paso.set(paso);
    window.scrollTo(0, 0);
  }

  async continuar() {
    if (this.ocupado() || this.foto()?.procesando() || this.domicilio()?.consultando()) {
      return;
    }

    const error = this.validarPersonales();
    if (error) {
      this.cambiarPaso(1);
      this.api.avisos.mostrar(error, true);
      return;
    }

    if (this.paso() === 1) {
      this.api.avisos.limpiar();
      this.cambiarPaso(2);
      return;
    }

    const direccion = this.domicilio();
    if (!this.id && (!this.fechaIngreso || this.fechaIngreso > this.hoy)) {
      this.api.avisos.mostrar('Ingresa una fecha de ingreso que no sea posterior a hoy.', true);
      return;
    }

    if (direccion?.colonias().length && !direccion.seleccion) {
      this.api.avisos.mostrar('Selecciona una colonia o captura el domicilio manualmente.', true);
      return;
    }

    if (direccion?.sinDesglosar && direccion.modificado && !direccion.reemplazar) {
      this.api.avisos.mostrar('Confirma que deseas sustituir el domicilio anterior.', true);
      return;
    }

    const domicilio = direccion?.modificado ? direccion.texto : null;
    if (direccion?.modificado && !domicilio && this.datos.domicilio) {
      this.api.avisos.mostrar('Captura el nuevo domicilio antes de guardar.', true);
      return;
    }
    if (domicilio && domicilio.length > 500) {
      this.api.avisos.mostrar('El domicilio completo supera los 500 caracteres. Abrevia los datos.', true);
      return;
    }

    const datos = {
      ...this.datos,
      fechaNacimiento: this.datos.fechaNacimiento || null,
      domicilio
    };
    await this.guardar(datos);
  }

  private async guardar(datos: Datos) {
    this.ocupado.set(true);
    try {
      const id = this.id
        ? await this.api.put('empleados/' + this.id, datos)
        : await this.api.post('empleados', {
            numeroEmpleado: this.numeroEmpleado,
            fechaIngreso: this.fechaIngreso,
            datos
          });

      if (!id) {
        return;
      }

      const imagen = this.foto()?.imagen;
      if (imagen && !await this.api.put('imagenes/foto/' + id, imagen)) {
        this.api.avisos.mostrar('Alta guardada sin fotografía. Vuelve a subirla desde el expediente.', true);
      } else {
        this.api.avisos.mostrar(this.id ? 'Expediente actualizado.' : 'Empleado registrado.');
      }

      const ruta = this.sesion.permite('expedientes.consultar') ? '/expedientes/' + id : '/empleados';
      await this.router.navigateByUrl(ruta);
    } finally {
      this.ocupado.set(false);
    }
  }
}
