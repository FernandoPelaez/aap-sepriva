import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '@core/services/api';
import { Documentos } from '@core/services/documentos';
import { Icono } from '@shared/components/icono/icono';
import { Chat, estados, Plantilla } from './modelos';

@Component({
  selector: 'sp-redaccion', imports: [FormsModule, Icono], templateUrl: './redaccion.html', styleUrl: './redaccion.scss'
})
export class Redaccion {
  private readonly api = inject(Api);
  readonly documentos = inject(Documentos);
  readonly chat = input.required<Chat>();
  readonly archivo = model<File | null>(null);
  readonly enviado = output<void>();
  readonly texto = signal('');
  readonly consentimiento = signal(false);
  readonly plantilla = signal<Plantilla | null>(null);
  readonly consultando = signal(false);
  readonly ocupado = signal(false);
  readonly vista = signal('');
  private readonly ahora = signal(Date.now());
  readonly abierta = computed(() => new Date(this.chat().hasta).getTime() > this.ahora());
  readonly limite = computed(() => this.archivo() ? 1024 : 4096);
  private solicitud?: string;

  constructor() {
    effect(limpiar => {
      const espera = new Date(this.chat().hasta).getTime() - Date.now();
      this.ahora.set(Date.now());
      if (espera > 0) {
        const timer = setTimeout(() => this.ahora.set(Date.now()), espera + 100);
        limpiar(() => clearTimeout(timer));
      }
    });
    effect(limpiar => {
      const archivo = this.archivo();
      const url = archivo ? URL.createObjectURL(archivo) : '';
      this.vista.set(url);
      limpiar(() => { if (url) URL.revokeObjectURL(url); });
    });
    effect(limpiar => {
      const documento = !!this.archivo();
      this.plantilla.set(null);
      this.consentimiento.set(false);
      this.consultando.set(!this.abierta());
      if (this.abierta()) return;
      let activo = true;
      limpiar(() => { activo = false; });
      void this.api.get<{plantilla: Plantilla | null}>('whatsapp/plantilla', { documento }).then(r => {
        if (activo) {
          this.plantilla.set(r?.plantilla ?? null);
          this.consultando.set(false);
        }
      });
    });
  }

  readonly listo = computed(() => !this.ocupado() && (this.abierta()
    ? (!!this.archivo() || !!this.texto().trim()) && this.texto().length <= this.limite()
    : !!this.plantilla() && this.consentimiento()));

  modificar(valor: string) {
    this.texto.set(valor);
    this.solicitud = undefined;
  }

  async adjuntar(archivo: File | null) {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    try {
      if (archivo && (!archivo.name.toLowerCase().endsWith('.pdf') || archivo.type !== 'application/pdf'
          || archivo.size > 100 * 1024 * 1024 || await archivo.slice(0, 5).text() !== '%PDF-'
          || !(await archivo.slice(-1024).text()).includes('%%EOF'))) {
        this.api.avisos.mostrar('Selecciona un PDF válido de hasta 100 MB.', true);
        return;
      }
      this.archivo.set(archivo);
      this.solicitud = undefined;
    } catch { this.api.avisos.mostrar('No se pudo abrir el PDF.', true); }
    finally { this.ocupado.set(false); }
  }

  async enviar() {
    if (!this.listo()) return;
    this.ocupado.set(true);
    try {
      const datos = new FormData();
      datos.set('solicitud', this.solicitud ??= crypto.randomUUID());
      const archivo = this.archivo();
      if (archivo) datos.set('pdf', archivo);
      if (this.abierta()) datos.set('texto', this.texto().trim());
      else {
        datos.set('plantilla', this.plantilla()!.nombre);
        datos.set('consentimiento', 'true');
      }
      const r = await this.api.post<{estado: string}>('whatsapp/conversaciones/' + this.chat().id + '/enviar', datos);
      if (!r) return;
      this.modificar('');
      this.archivo.set(null);
      this.consentimiento.set(false);
      this.api.avisos.mostrar(estados[r.estado], ['error', 'incierto'].includes(r.estado));
      this.enviado.emit();
    } finally { this.ocupado.set(false); }
  }
}
