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
  nombreCompleto: string;
  activo: boolean;
}

export interface Presencia {
  id: number;
  fecha: string;
  jornada: string;
  supervisorId: number;
  supervisor: string;
  empleadoId: number;
  numeroEmpleado: string;
  empleado: string;
  servicioId: number;
  claveServicio: string;
  servicio: string;
}
