import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Domicilio } from './domicilio';

describe('Captura del domicilio', () => {
  let domicilio: Domicilio;
  let http: HttpTestingController;
  const colonia = {
    nombre: 'Axotla',
    estado: 'Ciudad de México',
    municipio: 'Álvaro Obregón',
    ciudad: 'Ciudad de México'
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    domicilio = TestBed.createComponent(Domicilio).componentInstance;
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('recupera el alta y conserva la localidad al consultar el mismo código en edición', async () => {
    const fixture = TestBed.createComponent(Domicilio);
    const texto = 'Prueba, núm. 001, int. B, entre Uno y Dos, col. Axotla, ' +
      'Localidad manual, Álvaro Obregón, Ciudad de México, C.P. 01030';
    fixture.componentRef.setInput('anterior', texto);
    fixture.detectChanges();
    const edicion = fixture.componentInstance;
    expect(edicion.modificado).toBe(false);
    expect(edicion.codigo).toBe('01030');
    expect(edicion.exterior).toBe('001');
    const consulta = edicion.buscar(edicion.codigo);
    http.expectOne('/api/codigos-postales/01030').flush([colonia, { ...colonia, nombre: 'Florida' }]);
    await consulta;
    expect(edicion.seleccion?.nombre).toBe('Axotla');
    expect(edicion.texto).toBe(texto);
    edicion.interior = 'C';
    expect(edicion.modificado).toBe(true);
    expect(edicion.texto).toBe(texto.replace('int. B', 'int. C'));
  });

  it('respeta el domicilio anterior de texto libre sin consultar ni inferir campos', () => {
    const fixture = TestBed.createComponent(Domicilio);
    fixture.componentRef.setInput('anterior', 'Frente al parque, casa número 16');
    fixture.detectChanges();
    expect(fixture.componentInstance.sinDesglosar).toBe(true);
    expect(fixture.componentInstance.modificado).toBe(false);
    expect(fixture.componentInstance.reemplazar).toBe(false);
  });

  it('conserva el cero inicial y no envía el resto del domicilio', async () => {
    expect(domicilio.texto).toBeNull();
    domicilio.calle = 'Calle de prueba';
    domicilio.exterior = '001';
    domicilio.interior = 'B';
    domicilio.entreCalles = 'Uno y Dos';

    await domicilio.buscar('0103');
    await domicilio.buscar('0103x');
    http.expectNone(() => true);
    const consulta = domicilio.buscar('01030');
    const peticion = http.expectOne('/api/codigos-postales/01030');
    expect(peticion.request.method).toBe('GET');
    expect(peticion.request.body).toBeNull();
    peticion.flush([colonia]);
    await consulta;
    expect(domicilio.texto).toBe(
      'Calle de prueba, núm. 001, int. B, entre Uno y Dos, col. Axotla, ' +
      'Ciudad de México, Álvaro Obregón, Ciudad de México, C.P. 01030'
    );
  });

  it('ignora respuestas tardías y limpia la ubicación al cambiar el código', async () => {
    const primera = domicilio.buscar('81200');
    const segunda = domicilio.buscar('01030');
    http.expectOne('/api/codigos-postales/01030').flush([colonia]);
    await segunda;
    http.expectOne('/api/codigos-postales/81200').flush([]);
    await primera;
    expect(domicilio.colonia).toBe('Axotla');
    await domicilio.buscar('0103');
    expect(domicilio.estado).toBe('');
    expect(domicilio.colonia).toBe('');
    expect(domicilio.seleccion).toBeNull();
  });

  it('respeta la captura manual aunque la consulta siga en curso', async () => {
    const consulta = domicilio.buscar('01030');
    domicilio.manual();
    domicilio.colonia = 'Captura manual';
    http.expectOne('/api/codigos-postales/01030').flush([colonia]);
    await consulta;
    expect(domicilio.colonia).toBe('Captura manual');
    expect(domicilio.consultando()).toBe(false);
  });

  it('distingue ciudades por colonia y permite que falte la ciudad', async () => {
    const consulta = domicilio.buscar('01030');
    http.expectOne('/api/codigos-postales/01030').flush([
      colonia,
      { ...colonia, nombre: 'Otra', ciudad: null }
    ]);
    await consulta;
    expect(domicilio.estado).toBe(colonia.estado);
    expect(domicilio.ciudad).toBe('');
    expect(domicilio.seleccion).toBeNull();
    domicilio.elegir(domicilio.colonias()[0]);
    expect(domicilio.ciudad).toBe(colonia.ciudad);
    domicilio.elegir(domicilio.colonias()[1]);
    expect(domicilio.ciudad).toBe('');
  });
});
