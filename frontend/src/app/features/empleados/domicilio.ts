import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '@core/services/api';

interface Colonia {
  nombre: string;
  estado: string;
  municipio: string;
  ciudad: string | null;
}

@Component({
  selector: 'sp-domicilio',
  imports: [FormsModule],
  templateUrl: './domicilio.html',
  styleUrl: './domicilio.scss'
})
export class Domicilio {
  private readonly api = inject(Api);
  private consulta = 0;
  readonly colonias = signal<Colonia[]>([]);
  readonly consultando = signal(false);
  readonly mensaje = signal('');

  codigo = '';
  estado = '';
  municipio = '';
  ciudad = '';
  colonia = '';
  calle = '';
  exterior = '';
  interior = '';
  entreCalles = '';
  seleccion: Colonia | null = null;

  async buscar(codigo: string) {
    const consulta = ++this.consulta;
    this.codigo = codigo;
    this.mensaje.set('');
    this.consultando.set(false);
    if (this.colonias().length) {
      this.colonias.set([]);
      this.elegir(null);
    }

    if (!/^[0-9]{5}$/.test(codigo)) {
      return;
    }

    this.consultando.set(true);
    const resultados = await this.api.get<Colonia[]>('codigos-postales/' + codigo);
    // Una respuesta tardía no debe sustituir otra búsqueda ni una captura manual.
    if (consulta !== this.consulta) {
      return;
    }

    this.consultando.set(false);
    if (!resultados?.length) {
      this.mensaje.set(resultados
        ? 'Código sin resultados. Captura el domicilio manualmente.'
        : 'Catálogo no disponible. Captura el domicilio manualmente.'
      );
      return;
    }

    this.colonias.set(resultados);
    this.elegir(resultados.length === 1 ? resultados[0] : null);
  }

  elegir(colonia: Colonia | null) {
    this.seleccion = colonia;
    this.colonia = colonia?.nombre ?? '';
    this.estado = colonia?.estado ?? this.comun('estado');
    this.municipio = colonia?.municipio ?? this.comun('municipio');
    this.ciudad = colonia ? colonia.ciudad ?? '' : this.comun('ciudad');
  }

  private comun(campo: 'estado' | 'municipio' | 'ciudad') {
    const valor = this.colonias()[0]?.[campo];
    return valor && this.colonias().every(c => c[campo] === valor) ? valor : '';
  }

  manual() {
    this.consulta++;
    this.consultando.set(false);
    this.colonias.set([]);
    this.seleccion = null;
    this.mensaje.set('Captura manual activada.');
  }

  get texto(): string | null {
    const partes = [
      this.calle.trim(),
      this.exterior.trim() && 'núm. ' + this.exterior.trim(),
      this.interior.trim() && 'int. ' + this.interior.trim(),
      this.entreCalles.trim() && 'entre ' + this.entreCalles.trim(),
      this.colonia.trim() && 'col. ' + this.colonia.trim(),
      this.ciudad.trim(),
      this.municipio.trim(),
      this.estado.trim(),
      this.codigo && 'C.P. ' + this.codigo
    ];
    return partes.filter(Boolean).join(', ') || null;
  }
}
