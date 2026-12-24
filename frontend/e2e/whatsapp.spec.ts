import { expect, test } from '@playwright/test';

// Entorno de interfaz completamente interceptado. Nunca llama a una cuenta de Meta.
test('mensajes, borrador, notificaciones y plantilla en pantalla pequeña', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  const boton = (name: string) => page.getByRole('button', { name, exact: true });
  const ahora = Date.now();
  const fecha = new Date(ahora).toISOString();
  const permisos = ['consultar', 'enviar', 'documentos', 'notificaciones'].map(p => 'whatsapp.' + p);
  let pendiente = true;
  let envios = 0;
  const lista = (items: unknown[]) => ({ pagina: 1, tamano: 25, total: items.length, items });
  const contacto = { nombre: 'Ejemplo', telefono: '00000', actividad: fecha, ultimo: 'Consulta', pendientes: 0 };
  const aviso = { id: 1, conversacionId: 1, fecha, contacto: 'Ejemplo', texto: 'Consulta' };
  await page.routeWebSocket('**/api/whatsapp/tiempo-real', ws => {
    ws.onMessage(mensaje => {
      if (mensaje.toString().includes('"protocol"')) ws.send('{}\u001e');
    });
  });
  await page.route('**/api/**', async route => {
    const url = new URL(route.request().url());
    const path = url.pathname.slice('/api/'.length);
    switch (path) {
      case 'sesion':
        return route.fulfill({ json: { id: 1, permisos, nombreCompleto: 'Prueba', rol: 'Operación' } });
      case 'sesion/csrf':
        return route.fulfill({ status: 204 });
      case 'whatsapp/avisos':
        return route.fulfill({ json: { total: pendiente ? 1 : 0, avisos: lista([{ ...aviso, leido: !pendiente }]) } });
      case 'whatsapp/avisos/leer':
        pendiente = false;
        return route.fulfill({ status: 204 });
      case 'whatsapp/conversaciones':
        return route.fulfill({ json: { configurado: true, datos: lista([
          { ...contacto, id: 1, hasta: new Date(ahora + 60000).toISOString() },
          { ...contacto, id: 2, telefono: '00002', nombre: 'Segundo', hasta: new Date(ahora - 60000).toISOString() }
        ]) } });
      case 'whatsapp/conversaciones/1':
      case 'whatsapp/conversaciones/2':
        return route.fulfill({ json: lista([{ id: 1, tipo: 'text', texto: 'Consulta', estado: 'recibido', fecha }]) });
      case 'whatsapp/plantilla':
        return route.fulfill({ json: { plantilla: { nombre: 'prueba', texto: 'Plantilla de prueba' } } });
      case 'whatsapp/conversaciones/1/enviar':
        envios++;
        return route.fulfill({ json: { id: 2, estado: 'incierto' } });
      default:
        return route.abort();
    }
  });
  await page.goto('/whatsapp');
  await boton('Notificaciones, 1 sin leer').click();
  await boton('Marcar como leída').click();
  await boton('Cerrar notificaciones').click();
  await expect(boton('Notificaciones, 0 sin leer')).toBeVisible();
  await page.getByRole('button', { name: /Ejemplo.*00000/ }).click();
  const mensaje = page.getByRole('textbox', { name: 'Mensaje', exact: true });
  await mensaje.fill('Respuesta en curso');
  await boton('Actualizar').click();
  await expect(mensaje).toHaveValue('Respuesta en curso');
  expect(envios).toBe(0);
  await boton('Enviar').click();
  await expect(page.getByText(/Sin confirmar/)).toBeVisible();
  expect(envios).toBe(1);
  await boton('Volver a conversaciones').click();
  await page.getByRole('button', { name: /Segundo.*00002/ }).click();
  await expect(page.getByText('Plantilla de prueba')).toBeVisible();
  await expect(boton('Enviar')).toBeDisabled();
  await page.getByRole('checkbox').check();
  await expect(boton('Enviar')).toBeEnabled();
  expect(envios).toBe(1);
});
