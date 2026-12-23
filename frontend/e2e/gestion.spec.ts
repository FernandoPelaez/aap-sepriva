import { expect, test } from '@playwright/test';
import { comprobarEdicion } from './expediente';

test('flujo real de personal, servicios y asistencia', async ({ page }) => {
  const usuario = process.env['E2E_USUARIO'];
  const clave = process.env['E2E_CLAVE'];
  if (!usuario || !clave || process.env['E2E_BASE_PRUEBAS'] !== 'si')
    throw new Error('Configura una cuenta exclusiva de pruebas y E2E_BASE_PRUEBAS=si.');

  const errores: string[] = [];
  page.on('pageerror', e => errores.push(e.name));
  page.on('console', mensaje => {
    if (mensaje.text().includes('NG01354')) errores.push('NG01354');
  });
  const campo = (nombre: string) => page.getByLabel(nombre, { exact: true });
  const boton = (name: string) => page.getByRole('button', { name, exact: true });
  const enlace = (name: string) => page.getByRole('link', { name, exact: true });
  const opcion = (nombre: string, label: string) =>
    page.getByRole('combobox', { name: nombre, exact: true }).selectOption({ label });
  const ver = async (titulo: string) =>
    expect(page.getByRole('heading', { name: titulo, exact: true })).toBeVisible();

  await page.goto('/acceso');
  await campo('Nombre de usuario').fill(usuario);
  await campo('Contraseña').fill(clave);
  await boton('Iniciar sesión').click();
  await ver('Inicio');
  await enlace('Registrar asistencia').click();
  await ver('Registrar asistencia');
  await enlace('Inicio').click();
  const folio = Date.now().toString().slice(-6);
  const guardia = 'Prueba Operativa ' + folio;
  const responsable = 'Prueba Responsable ' + folio;
  const ubicacion = { estado: 'Sinaloa', municipio: 'Ahome', ciudad: 'Los Mochis' };
  await page.route('**/api/codigos-postales/81220', route => route.fulfill({
    json: [
      { ...ubicacion, nombre: 'Jiquilpan' },
      { ...ubicacion, nombre: 'Sector Fátima' }
    ]
  }));
  await page.route('**/api/codigos-postales/00000', route => route.fulfill({ status: 503 }));

  for (const [codigo, nombre] of [['001' + folio, guardia], ['002' + folio, responsable]]) {
    if (nombre !== guardia) await enlace('Empleados').click();
    await enlace('Registrar empleado').click();
    await boton('Siguiente').click();
    await expect(campo('Número de empleado')).toBeVisible();
    await campo('Número de empleado').fill(codigo);
    await campo('Nombre completo').fill(nombre);
    if (nombre === guardia) {
      await campo('RFC').fill('INCOMPLETO');
      await boton('Siguiente').click();
      await expect(page.getByRole('alert')).toContainText('RFC');
      await campo('RFC').fill('XÑXX' + folio + 'ZZZ');
      const imagen = await page.evaluate(() => document.createElement('canvas').toDataURL());
      await page.locator('input[type=file]').setInputFiles({
        name: 'prueba.png',
        mimeType: 'image/png',
        buffer: Buffer.from(imagen.split(',')[1], 'base64')
      });
      await expect(boton('Cambiar fotografía')).toBeVisible();
    }
    await boton('Siguiente').click();
    if (nombre === guardia) {
      await campo('Código postal').fill('81220');
      await expect(campo('Estado')).toHaveValue('Sinaloa');
      await expect(campo('Municipio')).toHaveValue('Ahome');
      await expect(campo('Ciudad o localidad')).toHaveValue('Los Mochis');
      await opcion('Colonia', 'Jiquilpan');
      await campo('Calle').fill('Calle de prueba');
      await boton('Anterior').click();
      await expect(campo('Nombre completo')).toHaveValue(nombre);
      await expect(boton('Cambiar fotografía')).toBeVisible();
      await boton('Siguiente').click();
      await expect(campo('Calle')).toHaveValue('Calle de prueba');
    } else {
      await campo('Código postal').fill('00000');
      await expect(page.getByText(/Catálogo no disponible/)).toBeVisible();
      await campo('Colonia').fill('Colonia manual');
      await campo('Estado').fill('Sinaloa');
    }
    await campo('Fecha de ingreso').fill('2020-01-01');
    await boton('Dar de alta').click();
    await ver(nombre);
    await expect(page.getByText('Núm. ' + codigo, { exact: false })).toBeVisible();
    if (nombre === guardia) {
      await expect(page.getByText(/Calle de prueba, col. Jiquilpan/)).toBeVisible();
      await expect(page.getByRole('img', { name: 'Fotografía' })).toBeVisible();
    } else {
      await expect(page.getByText(/Colonia manual/)).toBeVisible();
    }
  }

  await boton('Dar de baja').click();
  await campo('Fecha de baja').fill('2020-02-01');
  await campo('Motivo de baja').fill('Prueba de baja');
  await boton('Confirmar baja').click();
  await expect(page.getByText('1 mes', { exact: true })).toBeVisible();
  await boton('Registrar reingreso').click();
  await campo('Fecha de reingreso').fill('2020-02-02');
  await boton('Confirmar reingreso').click();
  await expect(page.getByRole('cell', { name: 'Reingreso', exact: true })).toBeVisible();

  await comprobarEdicion(page, '001' + folio);
  await enlace('Configuración').click();
  await boton('Servicios').click();
  const servicio = 'T-' + folio;
  await campo('Clave del servicio').fill(servicio);
  await campo('Nombre del servicio').fill('Servicio de prueba');
  await opcion('Tipo de servicio', 'Temporal');
  await boton('Registrar servicio').click();
  await expect(page.getByText(servicio, { exact: true })).toBeVisible();
  await boton('Supervisores').click();
  await campo('Vincular empleado existente').fill(responsable);
  page.once('dialog', dialog => dialog.accept());
  await page.getByRole('button', { name: new RegExp(responsable) }).click();
  await expect(page.getByRole('cell', { name: responsable })).toBeVisible();

  await enlace('Asistencias').click();
  await expect(boton('Consultar')).toBeVisible();
  await enlace('Registrar asistencia').click();
  await ver('Registrar asistencia');
  await expect(boton('Consultar')).toHaveCount(0);
  await opcion('Supervisor', responsable);
  await opcion('Clasificación', 'Diurna');
  await opcion('Servicio', servicio + ' · Servicio de prueba');
  const elegir = async (empleado: string) => {
    await campo('Buscar por nombre o número').fill(empleado);
    await page.getByRole('button', { name: new RegExp(empleado + '.*Agregar empleado') }).click();
  };
  const registradas = page.getByRole('cell', { name: 'Registrada' });
  await elegir(guardia);
  await expect(registradas).toHaveCount(1);
  await elegir('002' + folio);
  await expect(registradas).toHaveCount(2);
  await elegir(guardia);
  await expect(page.getByRole('alert')).toContainText('ya está registrada');
  await expect(registradas).toHaveCount(2);
  await opcion('Clasificación', 'Nocturna');
  await elegir(guardia);
  await expect(registradas).toHaveCount(1);
  await expect(page.getByRole('cell', { name: 'Nocturna' })).toBeVisible();
  await enlace('Volver a asistencias').click();
  await expect(registradas).toHaveCount(3);
  await enlace('Reportes').click();
  await expect(page.getByRole('cell', { name: new RegExp(guardia) })).toHaveCount(2);
  await opcion('Periodo', 'Semanal');
  await boton('Consultar').click();
  await expect(page.getByRole('cell', { name: new RegExp(guardia) })).toHaveCount(2);
  await opcion('Reporte', 'Antigüedad laboral');
  await boton('Consultar').click();
  await expect(page.getByRole('row').filter({ hasText: guardia })).toContainText(/años?/);
  await enlace('Usuarios y seguridad').click();
  await boton('Auditoría').click();
  await expect(page.getByRole('cell', { name: 'asistencia.registrar' }).first()).toBeVisible();
  await enlace('Inicio').click();
  await expect(enlace(guardia)).toBeVisible();

  await page.setViewportSize({ width: 390, height: 844 });
  await expect(boton('Abrir menú')).toBeVisible();
  expect(await page.evaluate(() => document.body.scrollWidth <= window.innerWidth)).toBe(true);
  await boton('Abrir menú').click();
  await enlace('Asistencias').click();
  await ver('Asistencias');
  await boton('Menú de usuario').click();
  await enlace('Mi cuenta').click();
  await ver('Mi cuenta');
  await boton('Menú de usuario').click();
  await boton('Cerrar sesión').click();
  await ver('Iniciar sesión');
  expect(errores).toEqual([]);
});
