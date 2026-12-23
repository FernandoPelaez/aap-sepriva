#nullable enable
using System;
using Sepriva.Domain.Enums;

namespace Sepriva.Domain.Models;

public sealed class Asistencia
{
    public long Id { get; set; }
    public long RegistroAsistenciaId { get; set; }
    public long PeriodoLaboralId { get; set; }
    public long ServicioId { get; set; }
    public EstadoAsistencia Estado { get; set; }
    public DateTimeOffset RegistradoEn { get; set; }
}
