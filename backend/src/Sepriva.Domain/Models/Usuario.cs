#nullable enable
using System;

namespace Sepriva.Domain.Models;

// Cuenta de acceso; el hash no debe salir de la capa de seguridad.
public sealed class Usuario
{
    public long Id { get; set; }
    public long RolId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }
}
