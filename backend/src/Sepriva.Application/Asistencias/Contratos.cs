namespace Sepriva.Application.Asistencias;

public record Captura(DateOnly Fecha, [Range(1, long.MaxValue)] long SupervisorId,
    [EnumDataType(typeof(JornadaAsistencia))] JornadaAsistencia Jornada,
    [Range(1, long.MaxValue)] long ServicioId, [Range(1, long.MaxValue)] long EmpleadoId,
    [EnumDataType(typeof(EstadoAsistencia))] EstadoAsistencia Estado = EstadoAsistencia.Asistencia);
public record Correccion([Required] Captura Datos, [Required, MaxLength(160)] string Motivo);
public record Persona(long Id, string NumeroEmpleado, string NombreCompleto);
public record Presencia(long Id, DateOnly Fecha, JornadaAsistencia Jornada, long SupervisorId, string Supervisor,
    long EmpleadoId, string NumeroEmpleado, string Empleado, long ServicioId, string ClaveServicio, string Servicio,
    EstadoAsistencia Estado);
