namespace Sepriva.Domain.Models;

public sealed class ContactoWa
{
    public long Id { get; set; }
    public required string NumeroId { get; set; }
    public required string Telefono { get; set; }
    public string? Nombre { get; set; }
}

public sealed class ConversacionWa
{
    public long Id { get; set; }
    public long ContactoId { get; set; }
    public DateTimeOffset UltimaEntrada { get; set; }
    public DateTimeOffset Actividad { get; set; }
}

public sealed class MensajeWa
{
    public long Id { get; set; }
    public long ConversacionId { get; set; }
    public string? Externo { get; set; }
    public Guid? Solicitud { get; set; }
    public long? UsuarioId { get; set; }
    public required string Tipo { get; set; }
    public required string Texto { get; set; }
    public string? Referencia { get; set; }
    public required string Estado { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }

    // Los eventos de Meta pueden llegar repetidos y fuera de orden.
    public void Confirmar(string estado, DateTimeOffset fecha)
    {
        string[] orden = ["pendiente", "incierto", "aceptado", "enviado", "error", "entregado", "leido"];
        if (Estado == "recibido" || Array.IndexOf(orden, estado) <= Array.IndexOf(orden, Estado)) return;
        Estado = estado;
        if (fecha > ActualizadoEn) ActualizadoEn = fecha;
    }
}

public sealed class ArchivoWa
{
    public long Id { get; set; }
    public long MensajeId { get; set; }
    public string? MediaId { get; set; }
    public required string Nombre { get; set; }
    public required string Tipo { get; set; }
    public string? Huella { get; set; }
    public Guid? Clave { get; set; }
    public long? Bytes { get; set; }
    public int Intentos { get; set; }
    public DateTimeOffset? Proximo { get; set; }
}

public sealed class EventoWa
{
    public long Id { get; set; }
    public required string NumeroId { get; set; }
    public required string Externo { get; set; }
    public required string Estado { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public int? Codigo { get; set; }
}

public sealed class LecturaWa
{
    public long Id { get; set; }
    public long MensajeId { get; set; }
    public long UsuarioId { get; set; }
    public bool Aviso { get; set; }
    public DateTimeOffset? MensajeLeido { get; set; }
    public DateTimeOffset? AvisoLeido { get; set; }
}
