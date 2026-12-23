namespace Sepriva.Application.Personal;

public sealed class PersonalService(IStore db, Auditoria audit, Reloj reloj)
{
    public async Task<Page<FilaEmpleado>> Listar(string? buscar, bool? activo, int pagina)
    {
        var term = Texto.Buscar(buscar);
        var query = db.Query<EstadoLaboral>();
        if (activo.HasValue) query = query.Where(e => e.Activo == activo.Value);
        if (term.Length != 0)
            query = query.Where(e => e.NombreCompleto.ToLower().Contains(term) || e.NumeroEmpleado.ToLower().Contains(term));
        return Project(await db.Page(query.OrderBy(e => e.NombreCompleto).ThenBy(e => e.EmpleadoId), pagina));
    }

    private static Page<FilaEmpleado> Project(Page<EstadoLaboral> result) =>
        new(result.Items.Select(e => new FilaEmpleado(e.EmpleadoId, e.NumeroEmpleado, e.NombreCompleto,
            e.Activo, e.FechaIngresoActual, e.AntiguedadDias)).ToList(), result.Total, result.Pagina, result.Tamano);

    public async Task<Expediente> Consultar(long id)
    {
        var e = await Obtener(id);
        var estado = await db.First(db.Query<EstadoLaboral>().Where(x => x.EmpleadoId == id))
            ?? throw ReglaException.NoExiste();
        var historial = await db.List(db.Query<PeriodoLaboral>().Where(x => x.EmpleadoId == id)
            .OrderByDescending(p => p.FechaIngreso)
            .Select(p => new Periodo(p.Id, p.TipoIngreso, p.FechaIngreso, p.FechaBaja, p.MotivoBaja)));
        var datos = new DatosPersonales(e.NombreCompleto, e.Curp, e.Rfc, e.Nss, e.FechaNacimiento,
            e.Domicilio, e.Telefono, e.ContactoEmergencia);
        audit.Anotar("expediente.consultar", "empleados", id);
        await db.Flush();
        return new(id, e.NumeroEmpleado, datos, e.Fotografia != null, estado.Activo,
            estado.AntiguedadDias, estado.FechaIngresoOriginal, estado.FechaReingreso, historial);
    }

    public Task<long> Alta(Alta alta) => db.Transaction(async () =>
    {
        var e = new Empleado { NumeroEmpleado = alta.NumeroEmpleado.Trim() };
        await Asignar(e, alta.Datos);
        db.Add(e);
        await db.Flush();
        db.Add(HistorialLaboral.Abrir(e.Id, alta.FechaIngreso, reloj.Hoy, null));
        audit.Anotar("empleado.alta", "empleados", e.Id);
        return e.Id;
    });

    public Task<long> Editar(long id, DatosPersonales datos) => db.Transaction(async () =>
    {
        await Asignar(await Obtener(id), datos);
        audit.Anotar("empleado.editar", "empleados", id);
        return id;
    });

    public Task<long> Mover(long id, Movimiento cambio, bool reingreso) => db.Transaction(async () =>
    {
        var ultimo = await db.First(db.Query<PeriodoLaboral>().Where(p => p.EmpleadoId == id)
            .OrderByDescending(p => p.FechaIngreso)) ?? throw ReglaException.NoExiste();

        if (reingreso)
            db.Add(HistorialLaboral.Abrir(id, cambio.Fecha, reloj.Hoy, ultimo));
        else
        {
            HistorialLaboral.Cerrar(ultimo, cambio.Fecha, reloj.Hoy, cambio.Motivo);
            if (await db.Any(from a in db.Query<Asistencia>()
                join r in db.Query<RegistroAsistencia>() on a.RegistroAsistenciaId equals r.Id
                where a.PeriodoLaboralId == ultimo.Id && r.Fecha > cambio.Fecha select a.Id))
                throw ReglaException.Conflicto("Hay asistencias posteriores a la baja.");
        }

        audit.Anotar(reingreso ? "empleado.reingreso" : "empleado.baja", "empleados", id,
            new { fecha = cambio.Fecha });
        return id;
    });

    private async Task<Empleado> Obtener(long id) =>
        await db.First(db.Query<Empleado>().Where(e => e.Id == id)) ?? throw ReglaException.NoExiste();

    private async Task Asignar(Empleado e, DatosPersonales datos)
    {
        if (datos.FechaNacimiento >= reloj.Hoy)
            throw new ReglaException("Revisa la fecha de nacimiento.");

        e.NombreCompleto = datos.NombreCompleto.Trim();
        e.Curp = Texto.Identificador(datos.Curp, "CURP");
        e.Rfc = Texto.Identificador(datos.Rfc, "RFC");
        e.Nss = Texto.Identificador(datos.Nss, "NSS");
        e.FechaNacimiento = datos.FechaNacimiento;
        // Una edición sin cambios de domicilio conserva incluso el texto libre anterior.
        if (datos.Domicilio is not null)
            e.Domicilio = Texto.Opcional(datos.Domicilio);
        e.Telefono = Texto.Opcional(datos.Telefono);
        e.ContactoEmergencia = Texto.Opcional(datos.ContactoEmergencia);
        if (await db.Any(db.Query<Empleado>().Where(x => x.Id != e.Id &&
            (x.NumeroEmpleado == e.NumeroEmpleado || (e.Curp != null && x.Curp == e.Curp) ||
             (e.Nss != null && x.Nss == e.Nss) || (e.Rfc != null && x.Rfc == e.Rfc)))))
            throw ReglaException.Conflicto("El código o un identificador ya existe. Consulta el expediente para un reingreso.");
    }
}
