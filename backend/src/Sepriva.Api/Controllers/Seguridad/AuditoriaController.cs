namespace Sepriva.Api.Controllers.Seguridad;

[ApiController, Route("api/auditoria")]
public sealed class AuditoriaController(Auditoria service) : ControllerBase
{
    [HttpGet, Requiere(Accesos.VerAuditoria)]
    public Task<Page<Evento>> Consultar(int pagina = 1) => service.Consultar(pagina);
}
