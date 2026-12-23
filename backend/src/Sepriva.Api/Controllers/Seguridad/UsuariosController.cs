using Sepriva.Application.Configuracion;

namespace Sepriva.Api.Controllers.Seguridad;

[ApiController, Route("api/usuarios")]
public sealed class UsuariosController(UsuariosService service) : ControllerBase
{
    [HttpGet, Requiere(Accesos.Usuarios)]
    public Task<List<UsuarioDto>> Listar() => service.Listar();

    [HttpPost, Requiere(Accesos.Usuarios)]
    public Task<long> Crear(NuevaCuenta dto) => service.Crear(dto);

    [HttpPut("{id:long}/estado"), Requiere(Accesos.Usuarios)]
    public Task<long> Estado(long id, Estado dto) => service.Cambiar(id, dto.Activo, null);

    [HttpPut("{id:long}/rol"), Requiere(Accesos.Usuarios)]
    public Task<long> Rol(long id, Asignacion dto) => service.Cambiar(id, null, dto.RolId);
}
