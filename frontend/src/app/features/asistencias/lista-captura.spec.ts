import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { expect, it, vi } from 'vitest';
import { Sesion } from '@core/auth/sesion';
import { Api } from '@core/services/api';
import { Contexto, ListaCaptura, Marca } from './lista-captura';
import { MemoriaAsistencias } from './memoria-asistencias';

const dia: Contexto = { fecha: '2025-01-02', jornada: 'diurna', supervisorId: 7 };
const marca: Marca = {
  servicio: { id: 4, clave: 'T', nombre: 'Prueba', activo: true, tipo: 'temporal' },
  persona: { id: 9, numeroEmpleado: '009', nombreCompleto: 'Persona de prueba' },
  estado: 'falta'
};

function diferida<T>() {
  let resolve!: (valor: T) => void;
  const promise = new Promise<T>(resolver => { resolve = resolver; });
  return { promise, resolve };
}

function preparar(consulta = true) {
  const api = { get: vi.fn().mockResolvedValue([]), post: vi.fn(), avisos: { mostrar: vi.fn() } };
  const perfil = signal<number | null>(1);
  TestBed.configureTestingModule({ providers: [
    ListaCaptura,
    { provide: Api, useValue: api },
    { provide: Sesion, useValue: { permite: () => consulta, perfil } }
  ] });
  return { api, lista: TestBed.inject(ListaCaptura), perfil };
}

it('espera la confirmación, bloquea doble clic y evita una asistencia contradictoria', async () => {
  const { lista, api } = preparar();
  const pendiente = diferida<number>();
  api.post.mockReturnValue(pendiente.promise);
  await lista.recuperar(dia, [marca.servicio]);
  lista.agregar(marca.servicio);
  lista.agregar(marca.servicio);
  const guardado = lista.registrar(marca);
  await lista.registrar(marca);
  expect(lista.guardando()).toBe(true);
  expect(lista.resumen()).toEqual({ servicios: 1, asistencias: 0, faltas: 0 });
  expect(api.avisos.mostrar).not.toHaveBeenCalled();
  pendiente.resolve(20);
  await guardado;
  lista.retirar(marca.servicio.id);
  await lista.registrar({ ...marca, estado: 'asistencia' });
  expect(api.post).toHaveBeenCalledTimes(1);
  expect(api.post).toHaveBeenCalledWith('asistencias', { ...dia, empleadoId: 9, servicioId: 4, estado: 'falta' });
  expect(lista.resumen()).toEqual({ servicios: 1, asistencias: 0, faltas: 1 });
});

it('no añade registros si falla el guardado y permite volver a intentarlo', async () => {
  const { api, lista } = preparar(false);
  await lista.recuperar(dia, []);
  expect(api.get).not.toHaveBeenCalled();
  lista.agregar(marca.servicio);
  api.post.mockResolvedValueOnce(undefined).mockResolvedValueOnce(21);
  await lista.registrar(marca);
  expect(lista.guardando()).toBe(false);
  expect(lista.resumen().faltas).toBe(0);
  await lista.registrar(marca);
  expect(lista.resumen().faltas).toBe(1);
});

it('descarta la respuesta tardía de otra clasificación y bloquea una lista incompleta', async () => {
  const { api, lista } = preparar();
  const pendiente = diferida<unknown[]>();
  api.get.mockReturnValueOnce(pendiente.promise).mockResolvedValueOnce(undefined);
  const carga = lista.recuperar(dia, [marca.servicio]);
  await lista.recuperar({ ...dia, jornada: 'nocturna' }, [marca.servicio]);
  pendiente.resolve([{ servicioId: 4, estado: 'falta' }]);
  await carga;
  lista.agregar(marca.servicio);
  expect(lista.error()).toBe(true);
  expect(lista.grupos()).toEqual([]);
});

it('recupera servicios desactivados sin permitir nuevas marcas', async () => {
  const { api, lista } = preparar();
  api.get.mockResolvedValue([{ servicioId: 4, estado: 'asistencia' }]);
  await lista.recuperar(dia, [{ ...marca.servicio, activo: false }]);
  await lista.registrar(marca);
  expect(lista.resumen()).toEqual({ servicios: 1, asistencias: 1, faltas: 0 });
  expect(api.post).not.toHaveBeenCalled();
});

it('aísla los filtros de cada pestaña y los descarta al cerrar sesión', () => {
  const { perfil } = preparar();
  const memoria = TestBed.inject(MemoriaAsistencias);
  memoria.actual().consultas.faltas.buscar = '009';
  memoria.actual().volverA('nocturna', dia.fecha);
  expect(memoria.actual().pestana).toBe('nocturna');
  expect(memoria.actual().consultas.nocturna.buscar).toBe('');
  expect(memoria.actual().consultas.faltas.buscar).toBe('009');
  perfil.set(null);
  expect(memoria.actual().consultas.faltas.buscar).toBe('');
});
