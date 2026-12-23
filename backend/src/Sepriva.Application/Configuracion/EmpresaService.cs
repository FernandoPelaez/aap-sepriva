namespace Sepriva.Application.Configuracion;

public record DatosEmpresa([Required, MaxLength(150)] string Nombre,
    [RegularExpression(@"[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}")] string? Rfc,
    [MaxLength(500)] string? Domicilio, [MaxLength(20)] string? Telefono,
    [EmailAddress, MaxLength(254)] string? Correo, bool TieneLogotipo = false);

public sealed class EmpresaService(IStore db, Auditoria audit)
{
    private async Task<Empresa> Empresa() => await db.First(db.Query<Empresa>().Where(e => e.Id == 1))
        ?? throw ReglaException.NoExiste();

    public async Task<DatosEmpresa> Consultar()
    {
        var e = await Empresa();
        return new(e.Nombre, e.Rfc, e.Domicilio, e.Telefono, e.Correo, e.Logotipo != null);
    }

    public Task<long> Actualizar(DatosEmpresa datos) => db.Transaction(async () =>
    {
        var e = await Empresa();
        e.Nombre = datos.Nombre.Trim();
        e.Rfc = Texto.Opcional(datos.Rfc);
        e.Domicilio = Texto.Opcional(datos.Domicilio);
        e.Telefono = Texto.Opcional(datos.Telefono);
        e.Correo = Texto.Opcional(datos.Correo);
        audit.Anotar("empresa.editar", "empresa", e.Id);
        return e.Id;
    });
}
