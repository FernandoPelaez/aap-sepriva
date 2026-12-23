#nullable enable
namespace Sepriva.Domain.Models;

// Vincula el supervisor con su expediente existente.
public sealed class Supervisor
{
    public long Id { get; set; }
    public long EmpleadoId { get; set; }
    public bool Activo { get; set; } = true;
}
