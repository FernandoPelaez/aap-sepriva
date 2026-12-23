namespace Sepriva.Api.Controllers.Seguridad;

[ApiController, Route("api/roles")]
public sealed class RolesController(RolesService roles) : ControllerBase
{
    [HttpGet, Requiere(Accesos.Roles, Accesos.Usuarios)]
    public Task<List<RolDto>> Listar() => roles.Listar();

    [HttpGet("permisos"), Requiere(Accesos.Roles)]
    public IReadOnlyDictionary<string, string> Permisos() => Accesos.Catalogo;

    [HttpPost, Requiere(Accesos.Roles)]
    public Task<long> Crear(DatosRol rol) => roles.Guardar(null, rol);

    [HttpPut("{id:long}"), Requiere(Accesos.Roles)]
    public Task<long> Editar(long id, DatosRol rol) => roles.Guardar(id, rol);
}
