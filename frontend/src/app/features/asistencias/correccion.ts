import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '@core/services/api';
import { Buscador } from '@shared/components/buscador/buscador';
import { Persona, Presencia, Servicio, Supervisor } from '@shared/models/comunes';
import { fecha, hoy } from '@shared/utilities/fechas';

@Component({
  selector: 'sp-correccion',
  imports: [FormsModule, Buscador],
  templateUrl: './correccion.html',
  styleUrl: './correccion.scss'
})
export class Correccion implements OnInit {
  private readonly api = inject(Api);
  readonly original = input.required<Presencia>();
  readonly servicios = input.required<Servicio[]>();
  readonly supervisores = input.required<Supervisor[]>();
  readonly cerrar = output<void>();
  readonly ocupado = signal(false);
  readonly hoy = hoy();
  readonly fecha = fecha;
  datos!: Presencia;
  motivo = '';

  ngOnInit() {
    this.datos = { ...this.original() };
  }

  elegir(persona: Persona) {
    this.datos.empleadoId = persona.id;
    this.datos.empleado = persona.nombreCompleto;
    this.datos.numeroEmpleado = persona.numeroEmpleado;
  }

  async guardar() {
    if (this.ocupado() || !this.motivo) return;
    this.ocupado.set(true);
    const { id, fecha, jornada, supervisorId, servicioId, empleadoId, estado } = this.datos;
    const exito = await this.api.put('asistencias/' + id, {
      datos: { fecha, jornada, supervisorId, servicioId, empleadoId, estado },
      motivo: this.motivo
    });
    this.ocupado.set(false);
    if (exito) {
      this.api.avisos.mostrar('Corrección registrada en auditoría.');
      this.cerrar.emit();
    }
  }
}
