using Sepriva.Application.Configuracion;

namespace Sepriva.Api.Controllers.Configuracion;

[ApiController, Route("api/respaldos")]
public sealed class RespaldosController(RespaldosService service) : ControllerBase
{
    [HttpGet, Requiere(Accesos.Historial)]
    public Task<List<Respaldo>> Listar(CancellationToken ct) => service.Listar(ct);

    [HttpPost, Requiere(Accesos.Respaldar)]
    public async Task<IActionResult> Solicitar(CancellationToken ct) => Accepted(new { id = await service.Solicitar(ct) });

    [HttpGet("{id:guid}"), Requiere(Accesos.Descargar)]
    public async Task<IActionResult> Descargar(Guid id, CancellationToken ct) =>
        File(await service.Descargar(id, ct), "application/octet-stream", $"sepriva-{id:N}.dump");
}
