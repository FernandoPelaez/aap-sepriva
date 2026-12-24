using Sepriva.Application.Configuracion;

namespace Sepriva.Application.Asistencias;

public record FiltroLista(DateOnly Desde, DateOnly Hasta, EstadoAsistencia Estado, JornadaAsistencia? Jornada,
    long? ServicioId, long? SupervisorId, long? EmpleadoId, string? Buscar);

public interface IListasPdf
{
    byte[] Generar(FiltroLista filtro, IReadOnlyList<AsistenciaDetalle> filas, DateOnly hoy, Stream? logo);
}

public sealed class DescargaListas(ConsultaAsistencias consulta, IStore db, ImagenesService imagenes, IListasPdf pdf,
    Auditoria audit, Reloj reloj)
{
    public async Task<(byte[] Contenido, string Nombre)> Descargar(FiltroLista filtro)
    {
        if (filtro.Estado == EstadoAsistencia.Asistencia && (filtro.Jornada == null || filtro.Desde != filtro.Hasta))
            throw new ReglaException("Elige un día y una clasificación para la lista.");
        HistorialLaboral.ValidarFecha(filtro.Hasta, reloj.Hoy);
        var q = consulta.Filtrar(filtro.Desde, filtro.Hasta, filtro.EmpleadoId, filtro.ServicioId,
            filtro.SupervisorId, filtro.Jornada, filtro.Buscar, filtro.Estado);
        var filas = await db.List(q.OrderBy(a => a.ClaveServicio).ThenBy(a => a.Fecha)
            .ThenBy(a => a.Jornada).ThenBy(a => a.Supervisor).ThenBy(a => a.Empleado).ThenBy(a => a.Id));
        if (filas.Count == 0) throw new ReglaException("No hay registros para el documento solicitado.", 404);
        using var logo = await Logo();
        var contenido = pdf.Generar(filtro, filas, reloj.Hoy, logo);
        var tipo = filtro.Estado == EstadoAsistencia.Falta ? "Faltas" : $"Asistencia_{filtro.Jornada}";
        audit.Anotar("asistencia.pdf", "asistencias", null, new { tipo, filtro.Desde, filtro.Hasta, total = filas.Count });
        await db.Flush();
        return (contenido, $"{tipo}_{filtro.Desde:yyyyMMdd}.pdf");
    }

    private async Task<Stream?> Logo()
    {
        try { return await imagenes.Leer(null); }
        catch (ReglaException e) when (e.Status == 404) { return null; }
    }
}
