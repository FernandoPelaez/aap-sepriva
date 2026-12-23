export interface Datos {
  nombreCompleto: string;
  curp: string | null;
  rfc: string | null;
  nss: string | null;
  fechaNacimiento: string | null;
  domicilio: string | null;
  telefono: string | null;
  contactoEmergencia: string | null;
}

export interface Periodo {
  id: number;
  tipoIngreso: string;
  fechaIngreso: string;
  fechaBaja: string | null;
  motivoBaja: string | null;
}

export interface Detalle {
  id: number;
  numeroEmpleado: string;
  datos: Datos;
  tieneFoto: boolean;
  activo: boolean;
  antiguedadDias: number | null;
  fechaIngresoOriginal: string | null;
  fechaReingreso: string | null;
  historial: Periodo[];
}
