#nullable enable
using System;
using Sepriva.Domain.Enums;

namespace Sepriva.Domain.Models;

// Encabezado de una lista de asistencia por fecha y jornada.
public sealed class RegistroAsistencia
{
    public long Id { get; set; }
    public DateOnly Fecha { get; set; }
    public long SupervisorId { get; set; }
    public JornadaAsistencia Jornada { get; set; }
    public long UsuarioId { get; set; }
    public DateTimeOffset CreadoEn { get; set; }
}
