import { expect, Page } from '@playwright/test';

export async function comprobarEdicion(page: Page, codigo: string) {
  const campo = (nombre: string) => page.getByLabel(nombre, { exact: true });
  const boton = (name: string) => page.getByRole('button', { name, exact: true });
  const enlace = (name: string) => page.getByRole('link', { name, exact: true });

  await enlace('Empleados').click();
  await campo('Buscar empleado').fill(codigo);
  await boton('Buscar').click();
  await page.getByRole('row').filter({ hasText: codigo }).getByRole('button', { name: /Acciones del empleado/ }).press('Enter');
  await enlace('Consultar expediente').click();
  await expect(enlace('Empleados')).toHaveClass(/expediente/);
  await page.getByRole('button', { name: /Acciones del empleado/ }).click();
  await enlace('Editar expediente').click();
  await campo('Teléfono').fill('0000000000');
  await boton('Siguiente').click();
  await expect(campo('Código postal')).toHaveValue('81220');
  await expect(campo('Colonia')).toHaveValue('Jiquilpan');
  await expect(campo('Calle')).toHaveValue('Calle de prueba');
  await boton('Guardar').click();
  await expect(page.getByText('0000000000', { exact: true })).toBeVisible();
  await expect(page.getByText(/Calle de prueba, col. Jiquilpan/)).toBeVisible();

  await page.getByRole('button', { name: /Acciones del empleado/ }).click();
  await enlace('Editar expediente').click();
  await boton('Siguiente').click();
  await campo('Código postal').fill('00000');
  await expect(page.getByText(/Catálogo no disponible/)).toBeVisible();
  await campo('Colonia').fill('Captura sin conexión');
  await boton('Guardar').click();
  await expect(page.getByText(/Captura sin conexión/)).toBeVisible();

  await page.getByRole('button', { name: /Acciones del empleado/ }).click();
  await enlace('Editar expediente').click();
  await boton('Siguiente').click();
  await campo('Código postal').fill('81220');
  await expect(campo('Municipio')).toHaveValue('Ahome');
  await expect(campo('Ciudad o localidad')).toHaveValue('Los Mochis');
  await page.getByRole('combobox', { name: 'Colonia' }).selectOption({ label: 'Sector Fátima' });
  await campo('Número exterior').fill('001');
  await campo('Número interior').fill('A');
  await campo('Entre calles').fill('Uno y Dos');
  await boton('Guardar').click();
  await expect(page.getByText(/núm. 001, int. A, entre Uno y Dos, col. Sector Fátima/)).toBeVisible();

  const descarga = page.waitForEvent('download');
  await page.getByRole('button', { name: /Acciones del empleado/ }).click();
  await enlace('Descargar PDF').click();
  const pdf = await descarga;
  expect(pdf.suggestedFilename()).toBe('Expediente_Empleado_' + codigo + '.pdf');
  expect(await pdf.failure()).toBeNull();
  await pdf.delete();
}
