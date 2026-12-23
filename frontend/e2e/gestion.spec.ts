import { expect, test } from '@playwright/test';

test('flujo real de personal, servicios y asistencia', async ({ page }) => {
  const usuario = process.env['E2E_USUARIO'];
  const clave = process.env['E2E_CLAVE'];
  if (!usuario || !clave || process.env['E2E_BASE_PRUEBAS'] !== 'si')
    throw new Error('Configura una cuenta exclusiva de pruebas y E2E_BASE_PRUEBAS=si.');

  const errores: string[] = [];
  page.on('pageerror', e => errores.push(e.name));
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
  const folio = Date.now().toString().slice(-6);
  const guardia = 'Prueba Operativa ' + folio;
  const responsable = 'Prueba Responsable ' + folio;
  for (const [codigo, nombre] of [['001' + folio, guardia], ['002' + folio, responsable]]) {
    await enlace('Empleados').click();
    await enlace('Registrar empleado').click();
    await campo('Número de empleado').fill(codigo);
    await campo('Nombre completo').fill(nombre);
    await campo('Fecha de ingreso').fill('2020-01-01');
    await boton('Guardar').click();
    await ver(nombre);
    await expect(page.getByText('Núm. ' + codigo, { exact: false })).toBeVisible();
  }

  await boton('Dar de baja').click();
  await campo('Fecha de baja').fill('2020-02-01');
  await campo('Motivo de baja').fill('Prueba de baja');
  await boton('Confirmar baja').click();
  await boton('Registrar reingreso').click();
  await campo('Fecha de reingreso').fill('2020-02-02');
  await boton('Confirmar reingreso').click();
  await expect(page.getByRole('cell', { name: 'Reingreso', exact: true })).toBeVisible();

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
  await opcion('Supervisor', responsable);
  await opcion('Clasificación', 'Diurna');
  await opcion('Servicio', servicio + ' · Servicio de prueba');
  await campo('Buscar por nombre o número').fill(guardia);
  await page.getByRole('button', { name: new RegExp(guardia) }).click();
  await expect(page.getByRole('cell', { name: 'Registrada' })).toBeVisible();
  await enlace('Reportes').click();
  await expect(page.getByRole('cell', { name: new RegExp(guardia) })).toBeVisible();
  await opcion('Periodo', 'Semanal');
  await boton('Consultar').click();
  await expect(page.getByRole('cell', { name: new RegExp(guardia) })).toBeVisible();
  await enlace('Usuarios y seguridad').click();
  await boton('Auditoría').click();
  await expect(page.getByRole('cell', { name: 'asistencia.registrar' }).first()).toBeVisible();
  await enlace('Inicio').click();
  await expect(enlace(guardia)).toBeVisible();

  await page.setViewportSize({ width: 390, height: 844 });
  await expect(boton('Abrir menú')).toBeVisible();
  expect(await page.evaluate(() => document.body.scrollWidth <= window.innerWidth)).toBe(true);
  await boton('Abrir menú').click();
  await boton('Cerrar sesión').click();
  await ver('Iniciar sesión');
  expect(errores).toEqual([]);
});
