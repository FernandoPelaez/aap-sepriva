namespace Sepriva.Application.Personal;

public record Colonia(string Nombre, string Estado, string Municipio, string? Ciudad);

public interface ICatalogoPostal
{
    Task<IReadOnlyList<Colonia>> Buscar(string codigo, CancellationToken ct);
}

public sealed class CodigosPostales(ICatalogoPostal catalogo)
{
    public async Task<IReadOnlyList<Colonia>> Consultar(string codigo, CancellationToken ct)
    {
        if (codigo.Length != 5 || !codigo.All(char.IsAsciiDigit))
        {
            throw new ReglaException("El código postal debe tener cinco dígitos.", 400);
        }

        var colonias = await catalogo.Buscar(codigo, ct);
        return colonias
            .Distinct()
            .OrderBy(c => c.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
