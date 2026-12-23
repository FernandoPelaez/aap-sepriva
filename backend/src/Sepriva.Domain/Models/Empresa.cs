#nullable enable
namespace Sepriva.Domain.Models;

// Configuración general de la única empresa.
public sealed class Empresa
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Logotipo { get; set; }
    public string? Rfc { get; set; }
    public string? Domicilio { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
}
