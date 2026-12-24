import { Pagina } from '@shared/models/comunes';

export interface Chat {
  id: number;
  telefono: string;
  nombre: string | null;
  actividad: string;
  hasta: string;
  ultimo: string;
  pendientes: number;
}
export interface Listado { configurado: boolean; datos: Pagina<Chat> }
export interface Medio { id: number; tipo: string; nombre: string; disponible: boolean; pendiente: boolean }
export interface Mensaje {
  id: number;
  tipo: string;
  texto: string;
  fecha: string;
  estado: string;
  respuestaA: string | null;
  archivo: Medio | null;
}
export interface Plantilla { nombre: string; texto: string }
export interface Aviso { id: number; conversacionId: number; contacto: string; texto: string; fecha: string; leido: boolean }
export interface Bandeja { total: number; avisos: Pagina<Aviso> }
export const estados: Record<string, string> = {
  pendiente: 'Pendiente de confirmación', aceptado: 'Aceptado por Meta', enviado: 'Enviado',
  entregado: 'Entregado', leido: 'Leído', error: 'Falló el envío', incierto: 'Sin confirmar. Verifica antes de repetir.'
};
