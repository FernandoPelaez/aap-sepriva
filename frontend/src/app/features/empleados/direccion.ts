const etiquetas = {
  calle: 'Calle',
  exterior: 'Núm. exterior',
  interior: 'Núm. interior',
  entreCalles: 'Entre calles',
  colonia: 'Colonia',
  ciudad: 'Localidad',
  municipio: 'Municipio',
  estado: 'Estado',
  codigo: 'C.P.'
};

type Campo = keyof typeof etiquetas;
export type Direccion = Record<Campo, string>;
const campos = Object.keys(etiquetas) as Campo[];

function habitual(d: Direccion) {
  return [
    d.calle,
    d.exterior && 'núm. ' + d.exterior,
    d.interior && 'int. ' + d.interior,
    d.entreCalles && 'entre ' + d.entreCalles,
    d.colonia && 'col. ' + d.colonia,
    d.ciudad,
    d.municipio,
    d.estado,
    d.codigo && 'C.P. ' + d.codigo
  ].filter(Boolean).join(', ');
}

// Las altas anteriores se guardaron como texto. Solo se separan formatos reversibles.
export function desglosar(texto: string): Direccion | null {
  const datos = Object.fromEntries(campos.map(c => [c, ''])) as Direccion;
  const partes = texto.split(', ');
  const colonia = partes.findIndex(p => p.startsWith('col. '));
  if (colonia >= 0 && [4, 5].includes(partes.length - colonia) && /^C\.P\. \d{5}$/.test(partes.at(-1)!)) {
    datos.codigo = partes.pop()!.slice(5);
    datos.estado = partes.pop()!;
    datos.municipio = partes.pop()!;
    if (partes.length > colonia + 1) datos.ciudad = partes.pop()!;
    datos.colonia = partes.pop()!.slice(5);
    for (const parte of partes) {
      if (parte.startsWith('núm. ')) datos.exterior = parte.slice(5);
      else if (parte.startsWith('int. ')) datos.interior = parte.slice(5);
      else if (parte.startsWith('entre ')) datos.entreCalles = parte.slice(6);
      else datos.calle = parte;
    }
    if (habitual(datos) === texto) return datos;
  }

  const detalle = {} as Direccion;
  const lineas = texto.split('\n');
  for (const campo of campos) {
    const prefijo = etiquetas[campo] + ': ';
    detalle[campo] = lineas[0]?.startsWith(prefijo) ? lineas.shift()!.slice(prefijo.length) : '';
  }
  return lineas.length === 0 && etiquetar(detalle) === texto ? detalle : null;
}

function etiquetar(d: Direccion) {
  return campos.filter(c => d[c]).map(c => etiquetas[c] + ': ' + d[c]).join('\n');
}

export function formatear(direccion: Direccion): string | null {
  const datos = Object.fromEntries(campos.map(c => [c, direccion[c].trim()])) as Direccion;
  const texto = habitual(datos);
  if (!texto) return null;
  const recuperados = desglosar(texto);
  // Una captura parcial o con comas internas necesita etiquetas para evitar ambigüedades.
  return recuperados && campos.every(c => recuperados[c] === datos[c]) ? texto : etiquetar(datos);
}
