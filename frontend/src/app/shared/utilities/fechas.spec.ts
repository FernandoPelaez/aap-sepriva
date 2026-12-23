import { describe, expect, it } from 'vitest';
import { fecha, rango } from './fechas';

describe('Fechas civiles', () => {
  it('mantiene el día sin conversión de zona', () => expect(fecha('2025-01-03')).toBe('03/01/2025'));
  it('deja en blanco la fecha desconocida', () => expect(fecha(null)).toBe('—'));
  it('calcula la semana de lunes a domingo al cambiar el año', () => {
    expect(rango('2025-01-05', 'semanal')).toEqual({ desde: '2024-12-30', hasta: '2025-01-05' });
  });
  it('incluye el último día en febrero bisiesto', () => {
    expect(rango('2024-02-03', 'mensual')).toEqual({ desde: '2024-02-01', hasta: '2024-02-29' });
  });
  it('limita el reporte diario a la fecha elegida', () => {
    expect(rango('2025-01-12', 'diaria')).toEqual({ desde: '2025-01-12', hasta: '2025-01-12' });
  });
});
