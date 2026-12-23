#nullable enable
using System;

namespace Sepriva.Domain.Models;

// Evento de auditoría sin credenciales ni datos personales innecesarios.
public sealed class EventoAuditoria
{
    public long Id { get; set; }
    public long? UsuarioId { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? EntidadId { get; set; }
    public string? Detalle { get; set; }
    public DateTimeOffset Fecha { get; set; }
}
