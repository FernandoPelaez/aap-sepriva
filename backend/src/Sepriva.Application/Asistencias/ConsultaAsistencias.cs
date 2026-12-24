using Sepriva.Application.Seguridad;

namespace Sepriva.Application.Asistencias;

public sealed class ConsultaAsistencias(IStore db, Reloj reloj, IActor actor)
{
    public Task<Page<Presencia>> Listar(DateOnly desde, DateOnly hasta, long? empleadoId,
        long? servicioId, long? supervisorId, JornadaAsistencia? jornada, string? buscar, int pagina,
        EstadoAsistencia estado) =>
        Paginar(Filtrar(desde, hasta, empleadoId, servicioId, supervisorId, jornada, buscar, estado), pagina);

    internal IQueryable<AsistenciaDetalle> Filtrar(DateOnly desde, DateOnly hasta, long? empleadoId,
        long? servicioId, long? supervisorId, JornadaAsistencia? jornada, string? buscar, EstadoAsistencia estado)
    {
        if (estado == EstadoAsistencia.Falta && !actor.Allows(Accesos.VerAsistencias))
            throw new ReglaException("Se necesita permiso para consultar asistencias.", 403);
        if (desde == default || hasta < desde || hasta.DayNumber - desde.DayNumber > 366)
            throw new ReglaException("Elige un intervalo válido de hasta un año.");
        if (!Enum.IsDefined(estado) || jornada.HasValue && !Enum.IsDefined(jornada.Value))
            throw new ReglaException("Clasificación o estado incorrecto.");

        var q = db.Query<AsistenciaDetalle>()
            .Where(a => a.Fecha >= desde && a.Fecha <= hasta && a.Estado == estado);
        if (empleadoId.HasValue) q = q.Where(a => a.EmpleadoId == empleadoId.Value);
        if (servicioId.HasValue) q = q.Where(a => a.ServicioId == servicioId.Value);
        if (supervisorId.HasValue) q = q.Where(a => a.SupervisorId == supervisorId.Value);
        if (jornada.HasValue) q = q.Where(a => a.Jornada == jornada.Value);
        var filtro = Texto.Buscar(buscar);
        if (filtro.Length > 0)
            q = q.Where(a => a.Empleado.ToLower().Contains(filtro) || a.NumeroEmpleado.ToLower().Contains(filtro));
        return q;
    }

    // Una sola cabecera, sin el corte de 25 filas de la consulta general.
    public async Task<List<Presencia>> Lista(DateOnly fecha, long supervisorId, JornadaAsistencia jornada)
    {
        HistorialLaboral.ValidarFecha(fecha, reloj.Hoy);
        if (supervisorId <= 0 || !Enum.IsDefined(jornada))
            throw new ReglaException("Selecciona un supervisor y una clasificación.");
        var filas = db.Query<AsistenciaDetalle>().Where(a => a.Fecha == fecha &&
            a.SupervisorId == supervisorId && a.Jornada == jornada).OrderBy(a => a.Id);
        return (await db.List(filas)).Select(Proyectar).ToList();
    }

    public Task<Page<Presencia>> Faltas(long empleadoId, int pagina) =>
        Paginar(db.Query<AsistenciaDetalle>()
            .Where(a => a.EmpleadoId == empleadoId && a.Estado == EstadoAsistencia.Falta), pagina);

    private async Task<Page<Presencia>> Paginar(IQueryable<AsistenciaDetalle> filas, int pagina)
    {
        var p = await db.Page(filas.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id), pagina);
        return new(p.Items.Select(Proyectar).ToList(), p.Total, p.Pagina, p.Tamano);
    }

    private static Presencia Proyectar(AsistenciaDetalle a) =>
        new(a.Id, a.Fecha, a.Jornada, a.SupervisorId, a.Supervisor,
            a.EmpleadoId, a.NumeroEmpleado, a.Empleado, a.ServicioId, a.ClaveServicio, a.Servicio, a.Estado);
}
