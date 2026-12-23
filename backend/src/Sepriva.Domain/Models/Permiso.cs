#nullable enable
namespace Sepriva.Domain.Models;

// Identifica una operación autorizable.
public sealed class Permiso
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}
