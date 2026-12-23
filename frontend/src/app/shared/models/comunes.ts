export interface Pagina<T> {
  items: T[];
  total: number;
  pagina: number;
  tamano: number;
}

export interface Persona {
  id: number;
  numeroEmpleado: string;
  nombreCompleto: string;
}

export interface Servicio {
  id: number;
  clave: string;
  nombre: string;
  tipo: 'temporal' | 'permanente';
  activo: boolean;
}

export interface Supervisor {
  id: number;
  empleadoId: number;
  numeroEmpleado: string;
  nombreCompleto: string;
  activo: boolean;
  vigente: boolean;
}

export type Jornada = 'diurna' | 'nocturna';
export type EstadoAsistencia = 'asistencia' | 'falta';

export interface Presencia {
  id: number;
  fecha: string;
  jornada: Jornada;
  estado: EstadoAsistencia;
  supervisorId: number;
  supervisor: string;
  empleadoId: number;
  numeroEmpleado: string;
  empleado: string;
  servicioId: number;
  claveServicio: string;
  servicio: string;
}
