using Sepriva.Application.Configuracion;

namespace Sepriva.Api.Controllers.Configuracion;

[ApiController, Route("api/imagenes")]
public sealed class ImagenesController(ImagenesService service) : ControllerBase
{
    [HttpGet("foto/{id:long}"), Requiere(Accesos.Expediente)]
    public async Task<IActionResult> Foto(long id) => File(await service.Leer(id), "image/png");

    [HttpGet("logo"), Requiere(Accesos.Empresa)]
    public async Task<IActionResult> Logo() => File(await service.Leer(null), "image/png");

    [HttpPut("foto/{id:long}"), Requiere(Accesos.Editar), RequestSizeLimit(1_048_576), Consumes("image/png")]
    public Task<long> CargarFoto(long id) => Cargar(id);

    [HttpPut("logo"), Requiere(Accesos.Empresa), RequestSizeLimit(1_048_576), Consumes("image/png")]
    public Task<long> CargarLogo() => Cargar(null);

    private async Task<long> Cargar(long? id)
    {
        using var stream = new MemoryStream();
        await Request.Body.CopyToAsync(stream, HttpContext.RequestAborted);
        return await service.Guardar(id, stream.ToArray());
    }
}
