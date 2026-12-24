namespace Sepriva.Application.WhatsApp;

public record Integracion(bool Configurada, bool Disponible, string? Numero, string Detalle);
public record Plantilla(string Nombre, string Idioma, string Texto, bool Documento);
public record ArchivoLocal(string Nombre, string Tipo, byte[] Contenido);
public record Adjunto(string MediaId, string Nombre, string Tipo, string? Huella);
public record Entrada(string Telefono, string? Nombre, string Externo, DateTimeOffset Fecha,
    string Tipo, string Texto, string? Referencia, Adjunto? Archivo);
public record Cambio(string Externo, string Estado, DateTimeOffset Fecha, int? Codigo, Guid? Solicitud);
public record Lote(List<Entrada> Entradas, List<Cambio> Cambios);
public record Respuesta(string Destino, Guid Solicitud, string Texto, ArchivoLocal? Pdf, Plantilla? Plantilla);
public record Resultado(string Estado, string? Externo = null);
public record Confirmacion(long Id, string Estado);
public record Chat(long Id, string? Nombre, string Telefono, DateTimeOffset Actividad, DateTimeOffset Hasta,
    string? Ultimo, int Pendientes);
public record Medio(long Id, string Nombre, string Tipo, bool Disponible, bool Pendiente);
public record Mensaje(long Id, string Tipo, string Texto, string Estado, DateTimeOffset Fecha,
    string? RespuestaA, Medio? Archivo);
public record Aviso(long Id, long ConversacionId, string Contacto, string Texto, DateTimeOffset Fecha, bool Leido);
public record Bandeja(int Total, Page<Aviso> Avisos);

public interface ICanal
{
    string NumeroId { get; }
    bool Configurado { get; }
    Task<Integracion> Verificar(CancellationToken ct);
    Task<Plantilla?> Plantilla(bool documento, CancellationToken ct);
    Task<Resultado> Enviar(Respuesta solicitud, CancellationToken ct);
    Task<ArchivoLocal> Descargar(Adjunto archivo, CancellationToken ct);
}

public interface IArchivosWa
{
    void Validar(ArchivoLocal archivo, bool envio);
    Task<Guid> Guardar(byte[] contenido, CancellationToken ct);
    Stream Abrir(Guid clave);
}

public interface IActualizaciones
{
    Task Avisar();
}
