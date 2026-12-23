using System.Text.Json;
using Sepriva.Application.Personal;

namespace Sepriva.Infrastructure.Postal;

// Alternativa para redes privadas con un catálogo SEPOMEX de CatalogMX fuera del proyecto.
public sealed class CatalogoLocal(string archivo) : ICatalogoPostal
{
    private record Fila(string Cp, string Asentamiento, string Estado, string Municipio, string? Ciudad);

    private readonly Lazy<Task<Dictionary<string, List<Colonia>>>> indice = new(() => Leer(archivo));

    public async Task<IReadOnlyList<Colonia>> Buscar(string codigo, CancellationToken ct)
    {
        try
        {
            var datos = await indice.Value.WaitAsync(ct);
            return datos.TryGetValue(codigo, out var colonias) ? colonias : [];
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            throw new ReglaException("El catálogo postal no está disponible. Captura el domicilio manualmente.", 503);
        }
    }

    private static async Task<Dictionary<string, List<Colonia>>> Leer(string ruta)
    {
        var datos = new Dictionary<string, List<Colonia>>();
        await using var archivo = File.OpenRead(ruta);
        await foreach (var fila in JsonSerializer.DeserializeAsyncEnumerable<Fila>(archivo, JsonSerializerOptions.Web))
        {
            if (fila is null || string.IsNullOrWhiteSpace(fila.Cp) || string.IsNullOrWhiteSpace(fila.Estado) ||
                string.IsNullOrWhiteSpace(fila.Municipio) || string.IsNullOrWhiteSpace(fila.Asentamiento))
            {
                continue;
            }

            if (!datos.TryGetValue(fila.Cp, out var colonias))
            {
                colonias = [];
                datos.Add(fila.Cp, colonias);
            }

            colonias.Add(new Colonia(fila.Asentamiento, fila.Estado, fila.Municipio, Texto.Opcional(fila.Ciudad)));
        }

        return datos;
    }
}
