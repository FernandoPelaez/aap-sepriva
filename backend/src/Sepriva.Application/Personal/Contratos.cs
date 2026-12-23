namespace Sepriva.Application.Personal;

public record DatosPersonales(
    [Required, MaxLength(200)] string NombreCompleto,
    [MaxLength(32)] string? Curp,
    [MaxLength(24)] string? Rfc,
    [MaxLength(24)] string? Nss,
    DateOnly? FechaNacimiento,
    [MaxLength(500)] string? Domicilio,
    [MaxLength(20)] string? Telefono,
    [MaxLength(20)] string? ContactoEmergencia);

public record Alta([Required, MaxLength(20)] string NumeroEmpleado,
    [Required] DatosPersonales Datos, DateOnly FechaIngreso);

public record Movimiento(DateOnly Fecha, [MaxLength(500)] string? Motivo);
public record FilaEmpleado(long Id, string NumeroEmpleado, string NombreCompleto, bool Activo,
    DateOnly? FechaIngresoActual, int? AntiguedadDias);
public record Periodo(long Id, TipoIngreso TipoIngreso, DateOnly FechaIngreso, DateOnly? FechaBaja, string? MotivoBaja);
public record Expediente(long Id, string NumeroEmpleado, DatosPersonales Datos, bool TieneFoto,
    bool Activo, int? AntiguedadDias, DateOnly? FechaIngresoOriginal, DateOnly? FechaReingreso, List<Periodo> Historial)
{
    public string? Antiguedad => AntiguedadLaboral.Describir(Historial.FirstOrDefault()?.FechaIngreso, AntiguedadDias);
}
