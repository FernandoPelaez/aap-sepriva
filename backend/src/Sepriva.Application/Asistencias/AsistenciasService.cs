namespace Sepriva.Application.Asistencias;

public sealed class AsistenciasService(IStore db, Auditoria audit, IActor actor, Reloj reloj)
{
    public Task<List<Persona>> Buscar(string? nombre, DateOnly fecha)
    {
        var term = Texto.Buscar(nombre);
        if (term.Length < 2) return Task.FromResult(new List<Persona>());
        return db.List((from e in db.Query<Empleado>()
                        join p in Vigentes(fecha) on e.Id equals p.EmpleadoId
                        where e.NombreCompleto.ToLower().Contains(term) || e.NumeroEmpleado.ToLower().Contains(term)
                        orderby e.NombreCompleto, e.Id
                        select new Persona(e.Id, e.NumeroEmpleado, e.NombreCompleto)).Take(25));
    }

    private IQueryable<PeriodoLaboral> Vigentes(DateOnly fecha) =>
        db.Query<PeriodoLaboral>().Where(p => p.FechaIngreso <= fecha && (p.FechaBaja == null || fecha <= p.FechaBaja));

    public async Task<Page<Presencia>> Listar(DateOnly desde, DateOnly hasta, long? empleadoId,
        long? servicioId, long? supervisorId, JornadaAsistencia? jornada, int pagina)
    {
        if (desde == default || hasta < desde || hasta.DayNumber - desde.DayNumber > 366)
            throw new ReglaException("Elige un intervalo válido de hasta un año.");

        var q = db.Query<AsistenciaDetalle>().Where(a => a.Fecha >= desde && a.Fecha <= hasta);
        if (empleadoId.HasValue) q = q.Where(a => a.EmpleadoId == empleadoId.Value);
        if (servicioId.HasValue) q = q.Where(a => a.ServicioId == servicioId.Value);
        if (supervisorId.HasValue) q = q.Where(a => a.SupervisorId == supervisorId.Value);
        if (jornada.HasValue) q = q.Where(a => a.Jornada == jornada.Value);

        var p = await db.Page(q.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id), pagina);
        return new(p.Items.Select(a => new Presencia(a.Id, a.Fecha, a.Jornada, a.SupervisorId, a.Supervisor,
            a.EmpleadoId, a.NumeroEmpleado, a.Empleado, a.ServicioId, a.ClaveServicio, a.Servicio)).ToList(),
            p.Total, p.Pagina, p.Tamano);
    }

    public Task<long> Registrar(Captura datos) => Guardar(datos, null, null);
    public Task<long> Corregir(long id, Correccion cambio) => Guardar(cambio.Datos, id, cambio.Motivo);

    private Task<long> Guardar(Captura c, long? id, string? motivo) => db.Transaction(async () =>
    {
        HistorialLaboral.ValidarFecha(c.Fecha, reloj.Hoy);
        var periodo = await db.First(Vigentes(c.Fecha).Where(p => p.EmpleadoId == c.EmpleadoId))
            ?? throw new ReglaException("El empleado no tenía un periodo vigente en esa fecha.");
        if (!await db.Any(db.Query<Servicio>().Where(s => s.Id == c.ServicioId && s.Activo)))
            throw new ReglaException("El servicio no está habilitado.");
        if (!await db.Any(from s in db.Query<Supervisor>()
                          join p in Vigentes(c.Fecha) on s.EmpleadoId equals p.EmpleadoId
                          where s.Id == c.SupervisorId && s.Activo select s.Id))
            throw new ReglaException("El supervisor no está habilitado o no tenía un periodo vigente.");

        var registro = await Encabezado(c);
        if (await db.Any(db.Query<Asistencia>().Where(x => x.RegistroAsistenciaId == registro.Id &&
            x.ServicioId == c.ServicioId && x.PeriodoLaboralId == periodo.Id && x.Id != id)))
            throw ReglaException.Conflicto("La asistencia ya está registrada en este servicio.");

        var movimiento = new Asistencia();
        object? anterior = null;
        if (id.HasValue)
        {
            movimiento = await db.First(db.Query<Asistencia>().Where(a => a.Id == id))
                ?? throw ReglaException.NoExiste();
            anterior = Referencias(movimiento);
            if (motivo is not ("Empleado incorrecto" or "Servicio incorrecto" or "Registro incorrecto"))
                throw new ReglaException("Selecciona un motivo de corrección.");
        }
        else db.Add(movimiento);

        movimiento.RegistroAsistenciaId = registro.Id;
        movimiento.ServicioId = c.ServicioId;
        movimiento.PeriodoLaboralId = periodo.Id;
        await db.Flush();
        audit.Anotar(id.HasValue ? "asistencia.corregir" : "asistencia.registrar", "asistencias",
            movimiento.Id, new { anterior, actual = Referencias(movimiento), motivo });
        return movimiento.Id;
    });

    private static object Referencias(Asistencia a) => new { a.RegistroAsistenciaId, a.ServicioId, a.PeriodoLaboralId };

    private async Task<RegistroAsistencia> Encabezado(Captura c)
    {
        var existente = await db.First(db.Query<RegistroAsistencia>().Where(r => r.Fecha == c.Fecha &&
            r.SupervisorId == c.SupervisorId && r.Jornada == c.Jornada));
        if (existente != null) return existente;

        var registro = new RegistroAsistencia
        {
            Fecha = c.Fecha, Jornada = c.Jornada, SupervisorId = c.SupervisorId, UsuarioId = actor.Id
        };
        db.Add(registro);
        await db.Flush();
        return registro;
    }
}
