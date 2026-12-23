namespace Sepriva.Application.Seguridad;

public sealed class Inicializador(IStore db, UsuariosService cuentas, Auditoria audit)
{
    public Task<long> Crear(NuevaCuenta cuenta, DatosRol rol) => db.Transaction(async () =>
    {
        if (await db.Any(db.Query<Usuario>()) || await db.Any(db.Query<Rol>()) || await db.Any(db.Query<Permiso>()))
            throw ReglaException.Conflicto("La inicialización requiere usuarios, roles y permisos vacíos.");

        if (rol.Permisos.Length == 0 || rol.Permisos.Distinct().Count() != rol.Permisos.Length ||
            rol.Permisos.Any(p => !Accesos.Catalogo.ContainsKey(p)))
            throw new ReglaException("Indica únicamente permisos explícitos y válidos.");

        var nuevo = new Rol { Nombre = rol.Nombre.Trim() };
        db.Add(nuevo);
        var permisos = Accesos.Catalogo.Select(p => new Permiso { Codigo = p.Key, Nombre = p.Value }).ToList();
        foreach (var permiso in permisos) db.Add(permiso);
        await db.Flush();
        foreach (var permiso in permisos.Where(p => rol.Permisos.Contains(p.Codigo)))
            db.Add(new RolPermiso { RolId = nuevo.Id, PermisoId = permiso.Id });

        var u = cuentas.Construir(cuenta with { RolId = nuevo.Id });
        db.Add(u);
        await db.Flush();
        audit.Anotar("seguridad.inicializar", "usuarios", u.Id, new { u.RolId, rol.Permisos }, u.Id);
        return u.Id;
    });
}
