#nullable enable
using Sepriva.Domain.Enums;

namespace Sepriva.Domain.Models;

// Servicio permanente o temporal disponible para asistencias.
public sealed class Servicio
{
    public long Id { get; set; }
    public string Clave { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public TipoServicio Tipo { get; set; }
    public bool Activo { get; set; } = true;
}
