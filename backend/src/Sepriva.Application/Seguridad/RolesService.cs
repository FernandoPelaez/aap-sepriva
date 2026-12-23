namespace Sepriva.Application.Seguridad;

public sealed class RolesService(IStore db, Auditoria audit, IActor actor)
{
    public async Task<List<RolDto>> Listar()
    {
        var roles = await db.List(db.Query<Rol>().OrderBy(r => r.Nombre));
        var grants = await db.List(from rp in db.Query<RolPermiso>()
                                   join p in db.Query<Permiso>() on rp.PermisoId equals p.Id
                                   select new { rp.RolId, p.Codigo });
        return roles.Select(r => new RolDto(r.Id, r.Nombre,
            grants.Where(g => g.RolId == r.Id).Select(g => g.Codigo).ToArray())).ToList();
    }

    public Task<long> Guardar(long? id, DatosRol dto) => db.Transaction(async () =>
    {
        var permisos = await db.List(db.Query<Permiso>().Where(p => dto.Permisos.Contains(p.Codigo)));
        if (permisos.Count != dto.Permisos.Length || dto.Permisos.Any(p => !Accesos.Catalogo.ContainsKey(p)))
            throw new ReglaException("Hay permisos desconocidos o repetidos.");

        var rol = new Rol();
        if (id.HasValue)
        {
            rol = await db.First(db.Query<Rol>().Where(r => r.Id == id)) ?? throw ReglaException.NoExiste();
            if (await db.Any(db.Query<Usuario>().Where(x => x.Id == actor.Id && x.RolId == id)))
                throw ReglaException.Conflicto("Otra cuenta autorizada debe modificar tu propio rol.");
        }
        else db.Add(rol);

        rol.Nombre = dto.Nombre.Trim();
        await db.Flush();
        var previos = await db.List(db.Query<RolPermiso>().Where(rp => rp.RolId == rol.Id));
        var nuevos = permisos.Select(p => p.Id).ToHashSet();
        foreach (var item in previos.Where(g => !nuevos.Contains(g.PermisoId))) db.Remove(item);
        foreach (var permisoId in nuevos.Except(previos.Select(g => g.PermisoId)))
            db.Add(new RolPermiso { RolId = rol.Id, PermisoId = permisoId });

        audit.Anotar("rol.guardar", "roles", rol.Id, new { antes = previos.Select(x => x.PermisoId), despues = nuevos });
        return rol.Id;
    });
}
