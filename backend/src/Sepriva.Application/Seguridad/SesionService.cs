namespace Sepriva.Application.Seguridad;

public sealed class SesionService(IStore db, IClaves claves, IActor actor, Auditoria audit, Reloj reloj)
{
    public async Task<Identidad?> Entrar(Credenciales dto)
    {
        var nombre = dto.NombreUsuario.Trim().ToLowerInvariant();
        var u = await db.First(db.Query<Usuario>().Where(x => x.NombreUsuario.ToLower() == nombre));
        if (!claves.Verificar(u, dto.Clave) || u is not { Activo: true })
        {
            audit.Anotar("sesion.denegada", "usuarios", usuario: 0);
            await db.Flush();
            return null;
        }

        audit.Anotar("sesion.abrir", "usuarios", u.Id, usuario: u.Id);
        await db.Flush();
        return await Sesion(u);
    }

    public async Task<Perfil?> Validar(long id, long version)
    {
        var u = await db.First(db.Query<Usuario>().Where(x => x.Id == id && x.Activo));
        return u is null || u.ActualizadoEn.UtcTicks != version ? null : (await Sesion(u)).Perfil;
    }

    private async Task<Identidad> Sesion(Usuario u)
    {
        var rol = await db.First(db.Query<Rol>().Where(r => r.Id == u.RolId)) ?? throw ReglaException.NoExiste();
        var permisos = await db.List(from rp in db.Query<RolPermiso>()
                                     join p in db.Query<Permiso>() on rp.PermisoId equals p.Id
                                     where rp.RolId == rol.Id select p.Codigo);
        return new(new Perfil(u.Id, u.NombreCompleto, u.NombreUsuario, u.Correo, rol.Nombre,
            permisos.ToArray(), reloj.Hoy), u.ActualizadoEn.UtcTicks);
    }

    public async Task Salir()
    {
        audit.Anotar("sesion.cerrar", "usuarios", actor.Id);
        await db.Flush();
    }

    public Task<long> Editar(Cuenta dto) => db.Transaction(async () =>
    {
        var u = await Actual();
        u.NombreUsuario = dto.NombreUsuario;
        u.Correo = dto.Correo.Trim();
        audit.Anotar("cuenta.editar", "usuarios", u.Id);
        return u.Id;
    });

    public Task<long> Cambiar(CambioClave dto) => db.Transaction(async () =>
    {
        var u = await Actual();
        if (!claves.Verificar(u, dto.Actual) || dto.Actual == dto.Nueva)
            throw new ReglaException("Revisa tu contraseña actual y elige una diferente.");
        u.PasswordHash = claves.Crear(u, dto.Nueva);
        audit.Anotar("cuenta.clave", "usuarios", u.Id);
        return u.Id;
    });

    private async Task<Usuario> Actual() => await db.First(db.Query<Usuario>().Where(u => u.Id == actor.Id && u.Activo))
        ?? throw ReglaException.NoExiste();
}
