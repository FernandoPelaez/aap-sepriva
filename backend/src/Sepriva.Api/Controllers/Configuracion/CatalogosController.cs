using Sepriva.Application.Configuracion;
using Sepriva.Application.Asistencias;

namespace Sepriva.Api.Controllers.Configuracion;

[ApiController, Route("api/catalogos")]
public sealed class CatalogosController(CatalogosService service) : ControllerBase
{
    [HttpGet("servicios"), Requiere(Accesos.Servicios, Accesos.Captura, Accesos.Correccion,
        Accesos.VerAsistencias, Accesos.Reportes)]
    public Task<List<ServicioDto>> Servicios() => service.Servicios();

    [HttpGet("supervisores"), Requiere(Accesos.Supervisores, Accesos.Captura, Accesos.Correccion, Accesos.VerAsistencias)]
    public Task<List<SupervisorDto>> Supervisores(DateOnly? fecha) => service.Supervisores(fecha);

    [HttpGet("candidatos"), Requiere(Accesos.Supervisores)]
    public Task<List<Persona>> Candidatos(string? nombre) => service.Candidatos(nombre);

    [HttpPost("servicios"), Requiere(Accesos.Servicios)]
    public Task<long> Crear(DatosServicio datos) => service.Crear(datos);

    [HttpPost("supervisores"), Requiere(Accesos.Supervisores)]
    public Task<long> Vincular(AltaSupervisor datos) => service.Vincular(datos.EmpleadoId);

    [HttpPut("servicios/{id:long}"), Requiere(Accesos.Servicios)]
    public Task<long> Servicio(long id, Estado datos) => service.EstadoServicio(id, datos.Activo);

    [HttpPut("supervisores/{id:long}"), Requiere(Accesos.Supervisores)]
    public Task<long> Supervisor(long id, Estado datos) => service.EstadoSupervisor(id, datos.Activo);
}
