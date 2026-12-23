#nullable enable
using System;

namespace Sepriva.Domain.Models;

// Identidad estable y datos del expediente.
public sealed class Empleado
{
    public long Id { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Curp { get; set; }
    public string? Rfc { get; set; }
    public string? Nss { get; set; }
    public string? Fotografia { get; set; }
    public DateOnly? FechaNacimiento { get; set; }
    public string? Domicilio { get; set; }
    public string? Telefono { get; set; }
    public string? ContactoEmergencia { get; set; }
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }
}
