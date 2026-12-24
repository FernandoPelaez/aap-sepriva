using Sepriva.Application.Asistencias;
using Sepriva.Domain.Enums;

namespace Sepriva.Api.Controllers.Asistencias;

[ApiController, Route("api/asistencias")]
public sealed class AsistenciasController(AsistenciasService service, ConsultaAsistencias consulta) : ControllerBase
{
    [HttpGet("personas"), Requiere(Accesos.Captura, Accesos.Correccion, Accesos.Supervisores)]
    public Task<List<Persona>> Buscar(string? nombre, DateOnly fecha) => service.Buscar(nombre, fecha);

    [HttpGet, Requiere(Accesos.VerAsistencias, Accesos.Reportes)]
    public Task<Page<Presencia>> Listar(DateOnly desde, DateOnly hasta, long? empleadoId, long? servicioId,
        long? supervisorId, JornadaAsistencia? jornada, string? buscar, int pagina = 1,
        EstadoAsistencia estado = EstadoAsistencia.Asistencia) =>
        consulta.Listar(desde, hasta, empleadoId, servicioId, supervisorId, jornada, buscar, pagina, estado);

    [HttpGet("pdf"), Requiere(Accesos.VerAsistencias), Requiere(Accesos.PdfAsistencias)]
    public async Task<IActionResult> Pdf([FromQuery] FiltroLista filtro, [FromServices] DescargaListas servicio)
    {
        var pdf = await servicio.Descargar(filtro);
        return File(pdf.Contenido, "application/pdf", pdf.Nombre);
    }

    [HttpGet("lista"), Requiere(Accesos.VerAsistencias)]
    public Task<List<Presencia>> Lista(DateOnly fecha, long supervisorId, JornadaAsistencia jornada) =>
        consulta.Lista(fecha, supervisorId, jornada);

    [HttpGet("faltas/empleado/{id:long}"), Requiere(Accesos.Expediente), Requiere(Accesos.VerAsistencias)]
    public Task<Page<Presencia>> Faltas(long id, int pagina = 1) => consulta.Faltas(id, pagina);

    [HttpPost, Requiere(Accesos.Captura)]
    public Task<long> Registrar(Captura dto) => service.Registrar(dto);

    [HttpPut("{id:long}"), Requiere(Accesos.Correccion)]
    public Task<long> Corregir(long id, Correccion dto) => service.Corregir(id, dto);
}
