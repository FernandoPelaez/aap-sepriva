export function fecha(dia?: string | null): string {
  return dia ? dia.split('-').reverse().join('/') : '—';
}

export function hoy(): string {
  const partes = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'America/Mazatlan', year: 'numeric', month: '2-digit', day: '2-digit'
  }).formatToParts(new Date());
  return ['year', 'month', 'day'].map(k => partes.find(p => p.type === k)?.value).join('-');
}

export function rango(dia: string, tipo: string) {
  const inicio = new Date(dia + 'T00:00:00Z');
  if (tipo === 'semanal') inicio.setUTCDate(inicio.getUTCDate() - ((inicio.getUTCDay() + 6) % 7));
  if (tipo === 'mensual') inicio.setUTCDate(1);
  const fin = new Date(inicio);
  if (tipo === 'semanal') fin.setUTCDate(fin.getUTCDate() + 6);
  if (tipo === 'mensual') fin.setUTCMonth(fin.getUTCMonth() + 1, 0);
  return { desde: inicio.toISOString().slice(0, 10), hasta: fin.toISOString().slice(0, 10) };
}
