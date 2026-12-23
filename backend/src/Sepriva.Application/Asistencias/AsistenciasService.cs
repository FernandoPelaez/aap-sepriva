namespace Sepriva.Application.Asistencias;

public sealed class AsistenciasService(IStore db, Auditoria audit, IActor actor, Reloj reloj)
{
    public Task<List<Persona>> Buscar(string? nombre, DateOnly fecha)
    {
        var term = Texto.Buscar(nombre);
        if (term.Length < 2 && !int.TryParse(term, out _)) return Task.FromResult(new List<Persona>());
        return db.List((from e in db.Query<Empleado>()
                        join p in Vigentes(fecha) on e.Id equals p.EmpleadoId
                        where e.NombreCompleto.ToLower().Contains(term) || e.NumeroEmpleado.ToLower().Contains(term)
                        orderby e.NumeroEmpleado.ToLower() == term descending, e.NombreCompleto, e.Id
                        select new Persona(e.Id, e.NumeroEmpleado, e.NombreCompleto)).Take(25));
    }

    private IQueryable<PeriodoLaboral> Vigentes(DateOnly fecha) =>
        db.Query<PeriodoLaboral>().Where(p => p.FechaIngreso <= fecha && (p.FechaBaja == null || fecha <= p.FechaBaja));

    public Task<long> Registrar(Captura datos) => Guardar(datos, null, null);
    public Task<long> Corregir(long id, Correccion cambio) => Guardar(cambio.Datos, id, cambio.Motivo);

    private Task<long> Guardar(Captura c, long? id, string? motivo) => db.Transaction(async () =>
    {
        HistorialLaboral.ValidarFecha(c.Fecha, reloj.Hoy);
        if (!Enum.IsDefined(c.Jornada) || !Enum.IsDefined(c.Estado))
            throw new ReglaException("Selecciona una clasificación y un estado válidos.");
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
            throw ReglaException.Conflicto("El empleado ya tiene una asistencia o falta en este servicio. Usa Corregir para modificarla.");

        var movimiento = new Asistencia();
        object? anterior = null;
        if (id.HasValue)
        {
            movimiento = await db.First(db.Query<Asistencia>().Where(a => a.Id == id))
                ?? throw ReglaException.NoExiste();
            anterior = Referencias(movimiento);
            if (motivo is not ("Empleado incorrecto" or "Servicio incorrecto" or "Registro incorrecto" or "Estado incorrecto"))
                throw new ReglaException("Selecciona un motivo de corrección.");
        }
        else db.Add(movimiento);

        movimiento.RegistroAsistenciaId = registro.Id;
        movimiento.ServicioId = c.ServicioId;
        movimiento.Estado = c.Estado;
        movimiento.PeriodoLaboralId = periodo.Id;
        await db.Flush();
        var alta = c.Estado == EstadoAsistencia.Falta ? "falta.registrar" : "asistencia.registrar";
        audit.Anotar(id.HasValue ? "asistencia.corregir" : alta, "asistencias", movimiento.Id,
            new { anterior, actual = Referencias(movimiento), motivo });
        return movimiento.Id;
    });

    private static object Referencias(Asistencia a) => new { a.RegistroAsistenciaId, a.ServicioId, a.PeriodoLaboralId, estado = a.Estado.ToString() };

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
