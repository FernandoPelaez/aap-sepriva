#nullable enable
using System;

namespace Sepriva.Domain.ReadModels;

// Proyección de v_estado_laboral; no se persiste como tabla.
public sealed class EstadoLaboral
{
    public long EmpleadoId { get; init; }
    public string NumeroEmpleado { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public DateOnly? FechaIngresoOriginal { get; init; }
    public long? PeriodoLaboralId { get; init; }
    public DateOnly? FechaIngresoActual { get; init; }
    public DateOnly? FechaReingreso { get; init; }
    public DateOnly? FechaBaja { get; init; }
    public string? MotivoBaja { get; init; }
    public bool Activo { get; init; }
    public int? AntiguedadDias { get; init; }
}
