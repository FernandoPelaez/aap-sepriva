import { Campana } from '../campana/campana';
import { Component, ElementRef, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { Sesion } from '@core/auth/sesion';
import { Icono } from '@shared/components/icono/icono';

@Component({
  selector: 'sp-header',
  imports: [Campana, Icono, RouterLink, RouterLinkActive],
  templateUrl: './header.html',
  styleUrl: './header.scss',
  host: {
    '(document:keydown.escape)': 'cerrar()',
    '(document:click)': 'cerrarFuera($event)',
    '(document:focusin)': 'cerrarFuera($event)'
  }
})
export class Header {
  private readonly elemento = inject(ElementRef<HTMLElement>);
  private readonly router = inject(Router);
  readonly sesion = inject(Sesion);
  readonly menu = signal<'modulos' | 'cuenta' | null>(null);

  alternar(menu: 'modulos' | 'cuenta') {
    this.menu.update(actual => actual === menu ? null : menu);
  }

  cerrar() {
    this.menu.set(null);
  }

  cerrarFuera(evento: Event) {
    if (this.menu() && !this.elemento.nativeElement.contains(evento.target as Node)) this.cerrar();
  }

  get expediente() {
    return this.router.lastSuccessfulNavigation()?.finalUrl?.toString().startsWith('/expedientes/');
  }

  readonly secciones = [
    { ruta: '/inicio', nombre: 'Inicio', permisos: ['inicio.consultar'] },
    { ruta: '/empleados', nombre: 'Empleados', permisos: ['empleados.listar'] },
    { ruta: '/asistencias', nombre: 'Asistencias', permisos: ['asistencias.consultar', 'asistencias.registrar', 'asistencias.corregir'] },
    { ruta: '/reportes', nombre: 'Reportes', permisos: ['reportes.consultar'] },
    { ruta: '/whatsapp', nombre: 'WhatsApp', permisos: ['whatsapp.consultar'] },
    { ruta: '/usuarios', nombre: 'Usuarios y seguridad', permisos: ['usuarios.gestionar', 'roles.gestionar', 'auditoria.consultar'] },
    { ruta: '/configuracion', nombre: 'Configuración', permisos: ['empresa.gestionar', 'servicios.gestionar', 'supervisores.gestionar', 'respaldos.consultar', 'respaldos.generar', 'whatsapp.configurar'] }
  ];
}
