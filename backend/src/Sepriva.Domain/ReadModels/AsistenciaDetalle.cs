#nullable enable
using System;
using Sepriva.Domain.Enums;

namespace Sepriva.Domain.ReadModels;

// Proyección de v_asistencias para consultas y reportes.
public sealed class AsistenciaDetalle
{
    public long Id { get; init; }
    public long RegistroAsistenciaId { get; init; }
    public DateOnly Fecha { get; init; }
    public JornadaAsistencia Jornada { get; init; }
    public long SupervisorId { get; init; }
    public string Supervisor { get; init; } = string.Empty;
    public long EmpleadoId { get; init; }
    public string NumeroEmpleado { get; init; } = string.Empty;
    public string Empleado { get; init; } = string.Empty;
    public long PeriodoLaboralId { get; init; }
    public long ServicioId { get; init; }
    public EstadoAsistencia Estado { get; init; }
    public string ClaveServicio { get; init; } = string.Empty;
    public string Servicio { get; init; } = string.Empty;
    public DateTimeOffset RegistradoEn { get; init; }
}
