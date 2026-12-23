export interface Usuario {
  id: number;
  nombreCompleto: string;
  nombreUsuario: string;
  correo: string;
  activo: boolean;
  rolId: number;
}

export interface Rol {
  id: number;
  nombre: string;
  permisos: string[];
}
