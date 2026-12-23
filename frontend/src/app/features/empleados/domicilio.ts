import { Component, inject, input, OnInit, signal } from '@angular/core';
import { ControlContainer, FormsModule, NgForm } from '@angular/forms';
import { Api } from '@core/services/api';
import { desglosar, formatear } from './direccion';

interface Colonia {
  nombre: string;
  estado: string;
  municipio: string;
  ciudad: string | null;
}

@Component({
  selector: 'sp-domicilio',
  imports: [FormsModule],
  viewProviders: [{ provide: ControlContainer, useExisting: NgForm }],
  templateUrl: './domicilio.html',
  styleUrl: './domicilio.scss'
})
export class Domicilio implements OnInit {
  readonly anterior = input<string | null>(null);
  private inicial: string | null = null;
  sinDesglosar = false;
  reemplazar = false;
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

  ngOnInit() {
    const anterior = this.anterior();
    if (!anterior) return;
    const datos = desglosar(anterior);
    if (datos) {
      Object.assign(this, datos);
      this.inicial = formatear(this);
    } else {
      this.sinDesglosar = true;
    }
  }

  async buscar(codigo: string) {
    const consulta = ++this.consulta;
    const mismaZona = this.codigo === codigo;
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
    if (mismaZona && this.colonia) {
      const actual = resultados.find(c => c.nombre === this.colonia &&
        c.estado === this.estado && c.municipio === this.municipio);
      if (actual) {
        this.seleccion = actual;
        return;
      }
    }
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

  get modificado() {
    return formatear(this) !== this.inicial;
  }

  get texto(): string | null {
    return formatear(this);
  }
}
