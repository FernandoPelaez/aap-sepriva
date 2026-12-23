#nullable enable
using System;
using Sepriva.Domain.Enums;

namespace Sepriva.Domain.Models;

// Historial laboral; cada reingreso inicia un periodo nuevo.
public sealed class PeriodoLaboral
{
    public long Id { get; set; }
    public long EmpleadoId { get; set; }
    public DateOnly FechaIngreso { get; set; }
    public TipoIngreso TipoIngreso { get; set; }
    public DateOnly? FechaBaja { get; set; }
    public string? MotivoBaja { get; set; }
}
