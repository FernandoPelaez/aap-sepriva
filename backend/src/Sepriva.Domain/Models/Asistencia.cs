#nullable enable
using System;

namespace Sepriva.Domain.Models;

// La existencia del registro representa la asistencia marcada.
public sealed class Asistencia
{
    public long Id { get; set; }
    public long RegistroAsistenciaId { get; set; }
    public long PeriodoLaboralId { get; set; }
    public long ServicioId { get; set; }
    public DateTimeOffset RegistradoEn { get; set; }
}
