using Sepriva.Application.Personal;

namespace Sepriva.Api.Controllers.Personal;

[ApiController, Route("api/empleados")]
public sealed class EmpleadosController(PersonalService service) : ControllerBase
{
    [HttpGet, Requiere(Accesos.Listar)]
    public Task<Page<FilaEmpleado>> Listar(string? buscar, bool? activo, int pagina = 1) =>
        service.Listar(buscar, activo, pagina);

    [HttpGet("{id:long}"), Requiere(Accesos.Expediente)]
    public Task<Expediente> Consultar(long id) => service.Consultar(id);

    [HttpGet("{id:long}/pdf"), Requiere(Accesos.Expediente)]
    public async Task<IActionResult> Descargar(long id, [FromServices] DescargaExpediente descarga)
    {
        var archivo = await descarga.Descargar(id);
        return File(archivo.Contenido, "application/pdf", archivo.Nombre);
    }

    [HttpPost, Requiere(Accesos.Alta)]
    public Task<long> Registrar(Alta datos) => service.Alta(datos);

    [HttpPut("{id:long}"), Requiere(Accesos.Editar)]
    public Task<long> Editar(long id, DatosPersonales datos) => service.Editar(id, datos);

    [HttpPost("{id:long}/baja"), Requiere(Accesos.Baja)]
    public Task<long> Baja(long id, Movimiento dto) => service.Mover(id, dto, false);

    [HttpPost("{id:long}/reingreso"), Requiere(Accesos.Reingreso)]
    public Task<long> Reingreso(long id, Movimiento dto) => service.Mover(id, dto, true);
}
