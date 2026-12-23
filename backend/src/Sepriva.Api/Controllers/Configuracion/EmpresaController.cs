using Sepriva.Application.Configuracion;

namespace Sepriva.Api.Controllers.Configuracion;

[ApiController, Route("api/empresa")]
public sealed class EmpresaController(EmpresaService service) : ControllerBase
{
    [HttpGet, Requiere(Accesos.Empresa)]
    public Task<DatosEmpresa> Consultar() => service.Consultar();

    [HttpPut, Requiere(Accesos.Empresa)]
    public Task<long> Guardar(DatosEmpresa dto) => service.Actualizar(dto);
}
