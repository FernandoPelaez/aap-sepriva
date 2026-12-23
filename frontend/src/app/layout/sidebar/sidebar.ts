import { Component, inject, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Sesion } from '@core/auth/sesion';
import { Icono } from '@shared/components/icono/icono';

@Component({
  selector: 'sp-sidebar', imports: [RouterLink, RouterLinkActive, Icono],
  templateUrl: './sidebar.html', styleUrl: './sidebar.scss'
})
export class Sidebar {
  readonly sesion = inject(Sesion);
  readonly cerrar = output<void>();
  readonly secciones = [
    { ruta: '/inicio', nombre: 'Inicio', permisos: ['inicio.consultar'] },
    { ruta: '/empleados', nombre: 'Empleados', permisos: ['empleados.listar'] },
    { ruta: '/asistencias', nombre: 'Asistencias', permisos: ['asistencias.consultar', 'asistencias.registrar', 'asistencias.corregir'] },
    { ruta: '/reportes', nombre: 'Reportes', permisos: ['reportes.consultar'] },
    { ruta: '/usuarios', nombre: 'Usuarios y seguridad', permisos: ['usuarios.gestionar', 'roles.gestionar', 'auditoria.consultar'] },
    { ruta: '/configuracion', nombre: 'Configuración', permisos: ['empresa.gestionar', 'servicios.gestionar', 'supervisores.gestionar', 'respaldos.consultar', 'respaldos.generar'] }
  ];
}
