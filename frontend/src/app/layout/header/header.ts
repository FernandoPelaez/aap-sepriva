import { Component, inject, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icono } from '@shared/components/icono/icono';
import { Sesion } from '@core/auth/sesion';

@Component({
  selector: 'sp-header', imports: [Icono, RouterLink],
  templateUrl: './header.html', styleUrl: './header.scss'
})
export class Header {
  readonly abrir = output<void>();
  readonly sesion = inject(Sesion);
  readonly fecha = new Intl.DateTimeFormat('es-MX', {
    dateStyle: 'full', timeZone: 'America/Mazatlan'
  }).format(new Date());
}
