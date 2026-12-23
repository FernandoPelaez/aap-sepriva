import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { Buscador } from '@shared/components/buscador/buscador';
import { Icono } from '@shared/components/icono/icono';
import { ListaAsistencia } from '@shared/components/lista-asistencia/lista-asistencia';
import { Pagina, Persona, Presencia, Servicio, Supervisor } from '@shared/models/comunes';
import { hoy } from '@shared/utilities/fechas';

@Component({
  selector: 'sp-asistencias',
  imports: [FormsModule, RouterLink, Buscador, Icono, ListaAsistencia],
  templateUrl: './asistencias.html',
  styleUrl: './asistencias.scss'
})
export class Asistencias {
  private readonly api = inject(Api);

  readonly permite = inject(Sesion).permite;
  readonly registro = inject(ActivatedRoute).snapshot.data['registro'] === true;

  // Estado del componente
  readonly servicios = signal<Servicio[]>([]);
  readonly supervisores = signal<Supervisor[]>([]);
  readonly pagina = signal<Pagina<Presencia> | undefined>(undefined);
  readonly ocupado = signal(false);
  readonly hoy = hoy();

  private turno = 0;

  // Filtros de consulta
  dia = this.hoy;
  jornada = '';
  supervisorId: number | null = null;
  servicioId: number | null = null;

  // Las correcciones requieren un motivo antes de guardarse.
  original: Presencia | null = null;
  persona: Persona | null = null;
  motivo = '';

  constructor() {
    void this.catalogos();
    void this.cargar();
  }

  // Obtiene los catálogos de servicios y supervisores
  private async catalogos() {
    const [servicios, supervisores] = await Promise.all([
      this.api.get<Servicio[]>('catalogos/servicios'),
      this.api.get<Supervisor[]>('catalogos/supervisores')
    ]);

    this.servicios.set((servicios ?? []).filter(s => !this.registro || s.activo));
    this.supervisores.set((supervisores ?? []).filter(s => !this.registro || s.activo));
  }

  // Valida las condiciones necesarias para registrar una asistencia
  get disponible() {
    return (
      !!this.dia &&
      this.dia <= this.hoy &&
      (this.jornada === 'diurna' || this.jornada === 'nocturna') &&
      this.servicios().some(s => s.id === this.servicioId && s.activo) &&
      this.supervisores().some(s => s.id === this.supervisorId && s.activo)
    );
  }

  // Consulta las asistencias según los filtros seleccionados
  async cargar(pagina = 1) {
    const turno = ++this.turno;

    this.pagina.set(undefined);

    if (!this.dia || !this.permite('asistencias.consultar') || (this.registro && !this.disponible)) {
      return;
    }

    const datos = await this.api.get<Pagina<Presencia>>('asistencias', {
      desde: this.dia,
      hasta: this.dia,
      jornada: this.jornada,
      supervisorId: this.supervisorId,
      servicioId: this.servicioId,
      pagina
    });

    // Evita mostrar resultados de solicitudes anteriores
    if (turno === this.turno) {
      this.pagina.set(datos);
    }
  }

  // Prepara los datos de la asistencia que se desea corregir
  corregir(item: Presencia) {
    this.original = item;

    this.persona = {
      id: item.empleadoId,
      numeroEmpleado: item.numeroEmpleado,
      nombreCompleto: item.empleado
    };

    this.dia = item.fecha;
    this.jornada = item.jornada;
    this.servicioId = item.servicioId;
    this.supervisorId = item.supervisorId;
    this.motivo = '';

    window.scrollTo(0, 0);
  }

  cancelar() {
    this.original = null;
    this.persona = null;
    return this.cargar();
  }

  seleccionar(persona: Persona) {
    if (this.ocupado() || !this.disponible) return;
    if (this.original) {
      this.persona = persona;
      return;
    }
    if (this.pagina()?.items.some(item => item.empleadoId === persona.id)) {
      this.api.avisos.mostrar('La asistencia ya está registrada en este servicio.', true);
      return;
    }
    void this.registrar(persona);
  }

  // Registra una asistencia nueva o corrige una existente
  async registrar(persona: Persona) {
    if (this.ocupado() || !this.disponible) {
      return;
    }

    const autorizado = this.original
      ? !!this.motivo && this.permite('asistencias.corregir')
      : this.registro && this.permite('asistencias.registrar');

    if (!autorizado) {
      return;
    }

    this.ocupado.set(true);

    const datos = {
      fecha: this.dia,
      jornada: this.jornada,
      supervisorId: this.supervisorId,
      servicioId: this.servicioId,
      empleadoId: persona.id
    };

    const id = this.original
      ? await this.api.put('asistencias/' + this.original.id, {
          datos,
          motivo: this.motivo
        })
      : await this.api.post('asistencias', datos);

    if (id) {
      this.api.avisos.mostrar(
        this.original
          ? 'Corrección registrada en auditoría.'
          : 'Asistencia registrada.'
      );

      await this.cancelar();
    }

    this.ocupado.set(false);
  }
}
