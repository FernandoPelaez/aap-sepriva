import { describe, expect, it } from 'vitest';
import { desglosar, formatear } from './direccion';

describe('Domicilios en la columna existente', () => {
  const base = {
    calle: 'Prueba', exterior: '012', interior: 'A', entreCalles: 'Uno y Dos',
    colonia: 'Axotla', ciudad: '', municipio: 'Álvaro Obregón', estado: 'Ciudad de México', codigo: '01030'
  };

  it.each([
    base,
    { ...base, calle: 'Calle con coma, esquina', colonia: 'Colonia, Norte' },
    { ...base, codigo: '', municipio: '', estado: '', calle: 'entre avenidas' },
    { ...base, municipio: '', ciudad: 'Localidad de prueba', interior: '' }
  ])('recupera todos los campos incluso con datos parciales o comas', datos => {
    expect(desglosar(formatear(datos)!)).toEqual(datos);
  });
});
