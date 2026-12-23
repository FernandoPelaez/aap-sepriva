import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { expect, it } from 'vitest';
import { Api } from './api';

// Verifica la conservación de códigos y filtros en los parámetros HTTP
it('envía los códigos como texto y conserva el filtro de inactivos', async () => {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting()
    ]
  });

  const client = TestBed.inject(Api);
  const http = TestBed.inject(HttpTestingController);

  const datos = client.get('empleados', {
    buscar: '0009',
    activo: false,
    sinValor: null
  });

  // Comprueba la URL y simula la respuesta del servidor
  const req = http.expectOne('/api/empleados?buscar=0009&activo=false');

  req.flush({ items: [] });

  // Valida la respuesta y las solicitudes pendientes
  expect(await datos).toEqual({ items: [] });
  http.verify();
});