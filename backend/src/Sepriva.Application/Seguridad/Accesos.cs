namespace Sepriva.Application.Seguridad;

// Catálogo de operaciones. Ningún rol se asigna aquí.
public static class Accesos
{
    public const string PdfAsistencias = "asistencias.pdf";
    public const string Conversaciones = "whatsapp.consultar";
    public const string Mensajes = "whatsapp.enviar";
    public const string Documentos = "whatsapp.documentos";
    public const string Archivos = "whatsapp.archivos";
    public const string Notificaciones = "whatsapp.notificaciones";
    public const string ConfigurarWhatsApp = "whatsapp.configurar";
    public const string Inicio = "inicio.consultar";
    public const string Listar = "empleados.listar";
    public const string Expediente = "expedientes.consultar";
    public const string Editar = "expedientes.editar";
    public const string Alta = "empleados.alta";
    public const string Baja = "empleados.baja";
    public const string Reingreso = "empleados.reingreso";
    public const string VerAsistencias = "asistencias.consultar";
    public const string Captura = "asistencias.registrar";
    public const string Correccion = "asistencias.corregir";
    public const string Reportes = "reportes.consultar";
    public const string Usuarios = "usuarios.gestionar";
    public const string Roles = "roles.gestionar";
    public const string Empresa = "empresa.gestionar";
    public const string Servicios = "servicios.gestionar";
    public const string Supervisores = "supervisores.gestionar";
    public const string VerAuditoria = "auditoria.consultar";
    public const string Respaldar = "respaldos.generar";
    public const string Historial = "respaldos.consultar";
    public const string Descargar = "respaldos.descargar";

    public static readonly Dictionary<string, string> Catalogo = new()
    {
        [PdfAsistencias] = "Descargar listas y reportes de faltas",
        [Conversaciones] = "Consultar conversaciones de WhatsApp",
        [Mensajes] = "Responder mensajes de WhatsApp",
        [Documentos] = "Enviar PDF por WhatsApp",
        [Archivos] = "Consultar y descargar archivos de WhatsApp",
        [Notificaciones] = "Consultar notificaciones de WhatsApp",
        [ConfigurarWhatsApp] = "Consultar y verificar la conexión de WhatsApp",
        [Inicio] = "Ver resumen de operación", [Listar] = "Listar empleados",
        [Expediente] = "Consultar expedientes", [Editar] = "Editar expedientes y fotos",
        [Alta] = "Registrar altas", [Baja] = "Dar de baja", [Reingreso] = "Registrar reingresos",
        [VerAsistencias] = "Consultar asistencias", [Captura] = "Capturar asistencias",
        [Correccion] = "Corregir asistencias", [Reportes] = "Consultar reportes",
        [Usuarios] = "Administrar cuentas", [Roles] = "Administrar roles y permisos",
        [Empresa] = "Configurar empresa", [Servicios] = "Administrar servicios",
        [Supervisores] = "Administrar supervisores", [VerAuditoria] = "Consultar auditoría",
        [Respaldar] = "Solicitar respaldo", [Historial] = "Consultar respaldos", [Descargar] = "Descargar respaldos"
    };
}
