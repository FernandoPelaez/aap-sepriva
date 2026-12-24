import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Sesion } from '@core/auth/sesion';
import { Avisos } from './avisos';

@Injectable({ providedIn: 'root' })
export class Documentos {
  private readonly http = inject(HttpClient);
  private readonly sesion = inject(Sesion);
  private readonly router = inject(Router);
  private readonly avisos = inject(Avisos);
  private pendiente?: { archivo: File; propietario: unknown };
  readonly ocupado = signal(false);
  get puedeEnviar() {
    return ['whatsapp.consultar', 'whatsapp.enviar', 'whatsapp.documentos'].every(p => this.sesion.permite(p));
  }

  retirar() {
    const copia = this.pendiente;
    this.pendiente = undefined;
    return copia?.propietario === this.sesion.perfil() ? copia?.archivo : undefined;
  }

  async obtener(ruta: string, compartir = false) {
    if (this.ocupado() || (compartir && !this.puedeEnviar)) return;
    this.ocupado.set(true);
    const propietario = this.sesion.perfil();
    try {
      const r = await firstValueFrom(this.http.get('/api/' + ruta, { responseType: 'blob', observe: 'response' }));
      if (!r.body || this.sesion.perfil() !== propietario) return;
      const nombre = r.headers.get('Content-Disposition')?.match(/filename="?([\w.-]+\.pdf)/i)?.[1] ?? 'Sepriva.pdf';
      if (compartir) {
        this.pendiente = { archivo: new File([r.body], nombre, { type: 'application/pdf' }), propietario };
        if (!await this.router.navigateByUrl('/whatsapp')) this.pendiente = undefined;
      } else {
        const enlace = document.createElement('a');
        enlace.href = URL.createObjectURL(r.body);
        enlace.download = nombre;
        enlace.click();
        setTimeout(() => URL.revokeObjectURL(enlace.href), 30000);
      }
    } catch {
      this.avisos.mostrar('No se pudo obtener el PDF. Revisa los filtros, permisos y conexión.', true);
    } finally { this.ocupado.set(false); }
  }
}
