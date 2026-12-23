#nullable enable
namespace Sepriva.Domain.Models;

// Asociación con clave primaria compuesta.
public sealed class RolPermiso
{
    public long RolId { get; set; }
    public long PermisoId { get; set; }
}
