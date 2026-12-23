#nullable enable
namespace Sepriva.Domain.Models;

// Agrupa permisos de acceso.
public sealed class Rol
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}
