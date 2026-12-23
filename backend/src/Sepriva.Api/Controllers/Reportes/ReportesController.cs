using Sepriva.Application.Reportes;
using Sepriva.Application.Asistencias;

namespace Sepriva.Api.Controllers.Reportes;

[ApiController, Route("api/reportes")]
public sealed class ReportesController(ReportesService service) : ControllerBase
{
    [HttpGet("inicio"), Requiere(Accesos.Inicio)]
    public Task<Resumen> Inicio() => service.Inicio();

    [HttpGet("personas"), Requiere(Accesos.Reportes)]
    public Task<List<Persona>> Personas(string? nombre) => service.Personas(nombre);

    [HttpGet("laboral"), Requiere(Accesos.Reportes)]
    public Task<Page<FilaLaboral>> Laboral(string tipo, DateOnly desde, DateOnly hasta, int pagina = 1) =>
        service.Laboral(tipo, desde, hasta, pagina);
}
