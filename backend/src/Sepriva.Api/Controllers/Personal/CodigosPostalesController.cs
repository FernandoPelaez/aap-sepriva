using Sepriva.Application.Personal;

namespace Sepriva.Api.Controllers.Personal;

[ApiController]
[Route("api/codigos-postales")]
public sealed class CodigosPostalesController(CodigosPostales servicio) : ControllerBase
{
    [HttpGet("{codigo}")]
    [Requiere(Accesos.Alta, Accesos.Editar)]
    public Task<IReadOnlyList<Colonia>> Consultar(string codigo, CancellationToken ct)
    {
        return servicio.Consultar(codigo, ct);
    }
}
