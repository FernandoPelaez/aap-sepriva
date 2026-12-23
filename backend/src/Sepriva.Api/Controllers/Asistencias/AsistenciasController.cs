using Sepriva.Application.Asistencias;

namespace Sepriva.Api.Controllers.Asistencias;

[ApiController, Route("api/asistencias")]
public sealed class AsistenciasController(AsistenciasService service) : ControllerBase
{
    [HttpGet("personas"), Requiere(Accesos.Captura, Accesos.Correccion, Accesos.Supervisores)]
    public Task<List<Persona>> Buscar(string? nombre, DateOnly fecha) => service.Buscar(nombre, fecha);

    [HttpGet, Requiere(Accesos.VerAsistencias, Accesos.Reportes)]
    public Task<Page<Presencia>> Listar(DateOnly desde, DateOnly hasta, long? empleadoId, long? servicioId,
        long? supervisorId, Domain.Enums.JornadaAsistencia? jornada, int pagina = 1) =>
        service.Listar(desde, hasta, empleadoId, servicioId, supervisorId, jornada, pagina);

    [HttpPost, Requiere(Accesos.Captura)]
    public Task<long> Registrar(Captura dto) => service.Registrar(dto);

    [HttpPut("{id:long}"), Requiere(Accesos.Correccion)]
    public Task<long> Corregir(long id, Correccion dto) => service.Corregir(id, dto);
}
