using Sepriva.Application.Personal;

namespace Sepriva.Application.Reportes;

public record MovimientoReciente(long Id, string NumeroEmpleado, string NombreCompleto, DateOnly Fecha, string Tipo);
public record Resumen(DateOnly Fecha, int Total, int Activos, int Inactivos, int Asistencias,
    List<MovimientoReciente> Altas, List<MovimientoReciente> Bajas);
public record FilaLaboral(string NumeroEmpleado, string NombreCompleto, string Estado, DateOnly? Fecha,
    DateOnly? Baja, int? AntiguedadDias)
{
    public string? Antiguedad => AntiguedadLaboral.Describir(Fecha, AntiguedadDias);
}

public sealed class ReportesService(IStore db, Reloj reloj)
{
    public Task<Resumen> Inicio() => db.Transaction(async () =>
    {
        var hoy = reloj.Hoy;
        var total = await db.Count(db.Query<Empleado>());
        var activos = await db.Count(db.Query<EstadoLaboral>().Where(e => e.Activo));
        var asistencias = await db.Count(db.Query<AsistenciaDetalle>()
            .Where(a => a.Fecha == hoy && a.Estado == EstadoAsistencia.Asistencia));
        return new Resumen(hoy, total, activos, total - activos, asistencias,
            await Recientes(false), await Recientes(true));
    });

    private Task<List<MovimientoReciente>> Recientes(bool baja) => db.List((
        from p in db.Query<PeriodoLaboral>()
        join e in db.Query<Empleado>() on p.EmpleadoId equals e.Id
        where !baja || p.FechaBaja != null
        orderby (baja ? p.FechaBaja : p.FechaIngreso) descending, p.Id descending
        select new MovimientoReciente(e.Id, e.NumeroEmpleado, e.NombreCompleto,
            baja ? p.FechaBaja!.Value : p.FechaIngreso,
            baja ? "Baja" : p.TipoIngreso == TipoIngreso.Ingreso ? "Alta" : "Reingreso")).Take(6));

    public async Task<Page<FilaLaboral>> Laboral(string tipo, DateOnly desde, DateOnly hasta, int pagina)
    {
        if (tipo is "altas" or "bajas")
        {
            if (desde == default || hasta < desde) throw new ReglaException("Revisa las fechas del reporte.");
            var baja = tipo == "bajas";
            var rows = from p in db.Query<PeriodoLaboral>()
                       join e in db.Query<Empleado>() on p.EmpleadoId equals e.Id
                       let fecha = baja ? p.FechaBaja : p.FechaIngreso
                       where fecha >= desde && fecha <= hasta
                       select new { e.NumeroEmpleado, e.NombreCompleto, p.Id, p.FechaIngreso, p.FechaBaja, p.TipoIngreso, fecha };
            var mov = await db.Page(rows.OrderByDescending(r => r.fecha).ThenByDescending(r => r.Id), pagina);
            return new(mov.Items.Select(x => new FilaLaboral(x.NumeroEmpleado, x.NombreCompleto,
                baja ? "Baja" : x.TipoIngreso == TipoIngreso.Ingreso ? "Alta" : "Reingreso",
                x.FechaIngreso, x.FechaBaja, null)).ToList(), mov.Total, pagina, mov.Tamano);
        }

        var q = db.Query<EstadoLaboral>();
        q = tipo switch
        {
            "activos" => q.Where(x => x.Activo),
            "inactivos" => q.Where(x => !x.Activo),
            "antiguedad" => q,
            _ => throw new ReglaException("Elige un reporte laboral disponible.")
        };
        var datos = await db.Page(q.OrderBy(x => x.NombreCompleto).ThenBy(x => x.EmpleadoId), pagina);
        return new(datos.Items.Select(e => new FilaLaboral(e.NumeroEmpleado, e.NombreCompleto,
            e.Activo ? "Activo" : "Inactivo", e.FechaIngresoActual, e.FechaBaja, e.AntiguedadDias)).ToList(),
            datos.Total, pagina, datos.Tamano);
    }

    public Task<List<Asistencias.Persona>> Personas(string? filtro)
    {
        var term = Texto.Buscar(filtro);
        if (term.Length < 2) return Task.FromResult(new List<Asistencias.Persona>());
        return db.List(db.Query<Empleado>().Where(e => e.NombreCompleto.ToLower().Contains(term)
                || e.NumeroEmpleado.ToLower().Contains(term))
            .OrderBy(e => e.NombreCompleto).Take(25)
            .Select(e => new Asistencias.Persona(e.Id, e.NumeroEmpleado, e.NombreCompleto)));
    }
}
