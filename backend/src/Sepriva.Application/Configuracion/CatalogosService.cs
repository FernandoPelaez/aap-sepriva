using Sepriva.Application.Asistencias;

namespace Sepriva.Application.Configuracion;

public record DatosServicio([Required, MaxLength(20)] string Clave, [Required, MaxLength(150)] string Nombre,
    [EnumDataType(typeof(TipoServicio))] TipoServicio Tipo = TipoServicio.Permanente);
public record AltaSupervisor([Range(1, long.MaxValue)] long EmpleadoId);
public record Estado(bool Activo);
public record ServicioDto(long Id, string Clave, string Nombre, TipoServicio Tipo, bool Activo);
public record SupervisorDto(long Id, long EmpleadoId, string NumeroEmpleado, string NombreCompleto,
    bool Activo, bool Vigente);

public sealed class CatalogosService(IStore db, Auditoria audit, Reloj reloj)
{
    public Task<List<ServicioDto>> Servicios() => db.List(db.Query<Servicio>().OrderBy(s => s.Clave)
        .Select(s => new ServicioDto(s.Id, s.Clave, s.Nombre, s.Tipo, s.Activo)));

    public Task<List<SupervisorDto>> Supervisores(DateOnly? fecha)
    {
        var dia = fecha ?? reloj.Hoy;
        var periodos = db.Query<PeriodoLaboral>().Where(p => p.FechaIngreso <= dia &&
            (p.FechaBaja == null || p.FechaBaja >= dia));
        return db.List(from s in db.Query<Supervisor>()
            join e in db.Query<Empleado>() on s.EmpleadoId equals e.Id
            orderby e.NombreCompleto
            select new SupervisorDto(s.Id, e.Id, e.NumeroEmpleado, e.NombreCompleto, s.Activo,
                periodos.Any(p => p.EmpleadoId == e.Id)));
    }

    public Task<List<Persona>> Candidatos(string? nombre)
    {
        var filtro = Texto.Buscar(nombre);
        if (filtro.Length < 2 && !int.TryParse(filtro, out _)) return Task.FromResult(new List<Persona>());
        var vinculados = db.Query<Supervisor>();
        return db.List((from e in db.Query<EstadoLaboral>()
            where e.Activo && !vinculados.Any(s => s.EmpleadoId == e.EmpleadoId)
                && (e.NombreCompleto.ToLower().Contains(filtro) || e.NumeroEmpleado.ToLower().Contains(filtro))
            orderby e.NumeroEmpleado.ToLower() == filtro descending, e.NombreCompleto, e.EmpleadoId
            select new Persona(e.EmpleadoId, e.NumeroEmpleado, e.NombreCompleto)).Take(25));
    }

    public Task<long> Crear(DatosServicio dto) => db.Transaction(async () =>
    {
        var clave = dto.Clave.Trim().ToUpperInvariant();
        if (await db.Any(db.Query<Servicio>().Where(s => s.Clave.ToUpper() == clave)))
            throw ReglaException.Conflicto("Ya existe esa clave de servicio.");
        var servicio = new Servicio { Clave = clave, Nombre = dto.Nombre.Trim(), Tipo = dto.Tipo };
        db.Add(servicio);
        await db.Flush();
        audit.Anotar("servicio.crear", "servicios", servicio.Id);
        return servicio.Id;
    });

    public Task<long> Vincular(long empleadoId) => db.Transaction(async () =>
    {
        await ValidarEmpleado(empleadoId);
        if (await db.Any(db.Query<Supervisor>().Where(s => s.EmpleadoId == empleadoId)))
            throw ReglaException.Conflicto("El empleado ya está vinculado. Revisa su estado en Supervisores.");
        var supervisor = new Supervisor { EmpleadoId = empleadoId };
        db.Add(supervisor);
        await db.Flush();
        audit.Anotar("supervisor.vincular", "supervisores", supervisor.Id);
        return supervisor.Id;
    });

    public Task<long> EstadoServicio(long id, bool activo) => db.Transaction(async () =>
    {
        var s = await db.First(db.Query<Servicio>().Where(x => x.Id == id)) ?? throw ReglaException.NoExiste();
        s.Activo = activo;
        audit.Anotar(activo ? "servicio.activar" : "servicio.desactivar", "servicios", id);
        return id;
    });

    public Task<long> EstadoSupervisor(long id, bool activo) => db.Transaction(async () =>
    {
        var s = await db.First(db.Query<Supervisor>().Where(x => x.Id == id)) ?? throw ReglaException.NoExiste();
        if (activo) await ValidarEmpleado(s.EmpleadoId);
        s.Activo = activo;
        audit.Anotar(activo ? "supervisor.activar" : "supervisor.desactivar", "supervisores", id);
        return id;
    });

    private async Task ValidarEmpleado(long id)
    {
        if (!await db.Any(db.Query<EstadoLaboral>().Where(e => e.EmpleadoId == id && e.Activo)))
            throw new ReglaException("Selecciona un empleado activo.");
    }
}
