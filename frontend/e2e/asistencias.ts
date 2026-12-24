import { expect, Page } from '@playwright/test';

export async function comprobarAsistencias(page: Page, folio: string, guardia: string, responsable: string) {
  const campo = (nombre: string) => page.getByLabel(nombre, { exact: true });
  const boton = (name: string) => page.getByRole('button', { name, exact: true });
  const enlace = (name: string) => page.getByRole('link', { name, exact: true });
  const opcion = (name: string, label: string) =>
    page.getByRole('combobox', { name, exact: true }).selectOption({ label });
  const estado = (name: string) => page.getByRole('cell', { name, exact: true });
  const grupo = (clave: string) => page.getByRole('region', { name: new RegExp(clave) });
  const principal = 'R-' + folio;
  const temporal = 'T-' + folio;

  await enlace('Configuración').click();
  await boton('Supervisores').click();
  await boton('Agregar supervisor').click();
  await campo('Buscar empleado activo').fill('002' + folio);
  page.once('dialog', dialog => dialog.accept());
  await page.getByRole('button', { name: new RegExp(responsable) }).click();
  await expect(estado(responsable)).toBeVisible();
  page.once('dialog', dialog => dialog.accept());
  await boton('Desactivar').click();
  await expect(estado('Inactivo')).toBeVisible();
  await boton('Activar').click();
  await expect(estado('Activo')).toBeVisible();

  await boton('Servicios').click();
  for (const [clave, nombre, accion] of [
    [principal, 'Servicio de prueba', 'Registrar servicio'],
    [temporal, 'Servicio auxiliar', 'Registrar temporal']
  ]) {
    await campo('Clave del servicio').fill(clave);
    await campo('Nombre del servicio').fill(nombre);
    await boton(accion).click();
    await expect(estado(clave)).toBeVisible();
  }

  await enlace('Asistencias').click();
  await enlace('Registrar asistencia').click();
  await opcion('Supervisor', responsable + ' · 002' + folio);
  await opcion('Clasificación', 'Diurna');
  const hoy = await campo('Fecha').inputValue();
  const agregar = async (clave: string, buscar = clave) => {
    await boton('Agregar servicio').click();
    await boton('Seleccionar servicio existente').click();
    await campo('Buscar servicio').fill(buscar);
    await page.getByRole('button', { name: new RegExp(clave) }).click();
    await expect(grupo(clave)).toBeVisible();
  };
  const elegir = async (clave: string, buscar: string, falta = false) => {
    const seccion = grupo(clave);
    const accion = falta ? 'Registrar falta' : 'Agregar asistencia';
    await seccion.getByRole('button', { name: accion, exact: true }).click();
    const campoEmpleado = seccion.getByRole('searchbox', { name: 'Buscar empleado para ' + accion.toLowerCase() });
    await expect(campoEmpleado).toHaveValue('');
    await campoEmpleado.fill(buscar);
    await seccion.getByRole('button', { name: new RegExp(buscar + '.*' + accion) }).click();
  };

  await agregar(principal);
  await elegir(principal, guardia);
  await expect(estado('Asistencia')).toHaveCount(1);
  await elegir(principal, '002' + folio);
  await expect(estado('Asistencia')).toHaveCount(2);
  await elegir(principal, guardia);
  await expect(page.getByRole('alert')).toContainText('ya tiene un registro');
  await elegir(principal, guardia, true);
  await expect(estado('Asistencia')).toHaveCount(2);
  await expect(estado('Falta')).toHaveCount(0);
  const nuevo = 'U-' + folio;
  await boton('Agregar servicio').click();
  await boton('Registrar nuevo servicio').click();
  await campo('Clave del servicio').fill(principal);
  await campo('Nombre del servicio').fill('Servicio desde lista');
  await boton('Registrar servicio').click();
  await expect(page.getByRole('dialog').getByRole('alert')).toBeVisible();
  await campo('Clave del servicio').fill(nuevo);
  await boton('Registrar servicio').click();
  await expect(grupo(nuevo)).toBeVisible();
  await expect(campo('Fecha')).toHaveValue(hoy);
  await expect(estado('Asistencia')).toHaveCount(2);
  await grupo(nuevo).getByRole('button', { name: 'Retirar servicio' }).click();
  await agregar(nuevo);
  await grupo(nuevo).getByRole('button', { name: 'Retirar servicio' }).click();
  await agregar(temporal, 'auxiliar');
  await elegir(temporal, '001' + folio, true);
  await expect(estado('Falta')).toHaveCount(1);
  await expect(page.locator('.resumen b')).toHaveText(['2', '2', '1']);

  await enlace('Volver a asistencias').click();
  await expect(boton('Diurnas')).toHaveAttribute('aria-pressed', 'true');
  await expect(estado('Asistencia')).toHaveCount(2);
  await expect(estado('Falta')).toHaveCount(0);
  await expect(boton('Corregir')).toHaveCount(0);
  await campo('Fecha').fill('2020-02-01');
  await expect(page.getByText('Sin asistencias para esta consulta.')).toBeVisible();
  await boton('Faltas').click();
  await expect(campo('Fecha')).toHaveValue(hoy);
  await expect(estado('Falta')).toHaveCount(1);
  await campo('Empleado').fill('001' + folio);
  await opcion('Servicio', temporal + ' · Servicio auxiliar');
  await opcion('Supervisor', responsable);
  await opcion('Clasificación', 'Nocturna');
  await expect(page.getByText('Sin faltas para esta consulta.')).toBeVisible();
  await opcion('Clasificación', 'Diurna');
  await expect(estado('Falta')).toHaveCount(1);
  await boton('Diurnas').click();
  await expect(campo('Fecha')).toHaveValue('2020-02-01');
  await boton('Faltas').click();
  await expect(campo('Empleado')).toHaveValue('001' + folio);
  await boton('Actualizar').click();
  await expect(campo('Empleado')).toHaveValue('001' + folio);
  await expect(boton('Faltas')).toHaveAttribute('aria-pressed', 'true');
  await boton('Continuar lista').click();
  await expect(page.locator('.resumen b')).toHaveText(['2', '2', '1']);
  await elegir(temporal, responsable);
  await expect(page.locator('.resumen b')).toHaveText(['2', '3', '1']);

  await opcion('Clasificación', 'Nocturna');
  await agregar(principal);
  await elegir(principal, guardia);
  await expect(estado('Asistencia')).toHaveCount(1);
  await agregar(temporal);
  await elegir(temporal, guardia, true);
  await expect(estado('Falta')).toHaveCount(1);
  await enlace('Volver a asistencias').click();
  await expect(boton('Nocturnas')).toHaveAttribute('aria-pressed', 'true');
  await expect(estado('Nocturna')).toHaveCount(1);
  await expect(estado('Falta')).toHaveCount(0);
  await boton('Diurnas').click();
  await expect(estado('Diurna')).toHaveCount(3);
  await expect(estado('Nocturna')).toHaveCount(0);
  await boton('Faltas').click();
  await expect(estado('Falta')).toHaveCount(1);
  await opcion('Clasificación', 'Ambas');
  await expect(estado('Falta')).toHaveCount(2);
  await expect(estado('Asistencia')).toHaveCount(0);

  await enlace('Empleados').click();
  await campo('Buscar empleado').fill('001' + folio);
  await boton('Buscar').click();
  await page.getByRole('row').filter({ hasText: guardia }).getByRole('button', { name: /Acciones del empleado/ }).press('Enter');
  await enlace('Consultar expediente').click();
  await boton('Consultar historial de faltas').click();
  await expect(estado('Falta')).toHaveCount(2);
}
