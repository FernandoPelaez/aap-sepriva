namespace Sepriva.Application.Seguridad;

public sealed class UsuariosService(IStore db, IClaves claves, IActor actor, Auditoria audit)
{
    public Task<List<UsuarioDto>> Listar() => db.List(db.Query<Usuario>().OrderBy(u => u.NombreCompleto)
        .Select(u => new UsuarioDto(u.Id, u.NombreCompleto, u.NombreUsuario, u.Correo, u.RolId, u.Activo)));

    public Task<long> Crear(NuevaCuenta dto) => db.Transaction(async () =>
    {
        await ValidarRol(dto.RolId);
        var u = Construir(dto);
        db.Add(u);
        await db.Flush();
        audit.Anotar("usuario.crear", "usuarios", u.Id, new { u.RolId });
        return u.Id;
    });

    internal Usuario Construir(NuevaCuenta dto)
    {
        var u = new Usuario
        {
            RolId = dto.RolId, NombreCompleto = dto.NombreCompleto.Trim(),
            NombreUsuario = dto.Cuenta.NombreUsuario, Correo = dto.Cuenta.Correo.Trim()
        };
        u.PasswordHash = claves.Crear(u, dto.Clave);
        return u;
    }

    public Task<long> Cambiar(long id, bool? activo, long? rolId) => db.Transaction(async () =>
    {
        if (id == actor.Id) throw ReglaException.Conflicto("No puedes modificar tu propio acceso.");
        var u = await db.First(db.Query<Usuario>().Where(x => x.Id == id)) ?? throw ReglaException.NoExiste();
        await ValidarRol(u.RolId);
        if (rolId.HasValue)
        {
            await ValidarRol(rolId.Value);
            u.RolId = rolId.Value;
        }
        if (activo.HasValue) u.Activo = activo.Value;
        audit.Anotar("usuario.actualizar", "usuarios", id, new { u.Activo, u.RolId });
        return id;
    });

    private async Task ValidarRol(long rolId)
    {
        if (!await db.Any(db.Query<Rol>().Where(r => r.Id == rolId)))
            throw new ReglaException("El rol no existe.");
        var permisos = await db.List(from rp in db.Query<RolPermiso>()
                                     join p in db.Query<Permiso>() on rp.PermisoId equals p.Id
                                     where rp.RolId == rolId select p.Codigo);
        if (permisos.Any(p => !actor.Allows(p)) && !actor.Allows(Accesos.Roles))
            throw new ReglaException("No puedes administrar un rol con permisos superiores.", 403);
    }
}
