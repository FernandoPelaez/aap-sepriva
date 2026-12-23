using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Sepriva.Application.Personal;

namespace Sepriva.Infrastructure.Postal;

public sealed class Postali(HttpClient http, IMemoryCache cache) : ICatalogoPostal
{
    private record Asentamiento(string Nombre, string? Ciudad);
    private record Respuesta(string Cp, string Estado, string Municipio, Asentamiento[] Asentamientos);

    public async Task<IReadOnlyList<Colonia>> Buscar(string codigo, CancellationToken ct)
    {
        var clave = $"sepomex:{codigo}";
        if (cache.TryGetValue(clave, out Colonia[]? almacenadas) && almacenadas != null)
        {
            return almacenadas;
        }

        try
        {
            // El contrato externo solo recibe el código postal validado por la aplicación.
            using var respuesta = await http.GetAsync(codigo, ct);
            if (respuesta.StatusCode == HttpStatusCode.NotFound)
            {
                return [];
            }

            respuesta.EnsureSuccessStatusCode();
            var datos = await respuesta.Content.ReadFromJsonAsync<Respuesta>(ct);
            if (datos?.Cp != codigo || string.IsNullOrWhiteSpace(datos.Estado) ||
                string.IsNullOrWhiteSpace(datos.Municipio) || datos.Asentamientos == null ||
                datos.Asentamientos.Any(a => string.IsNullOrWhiteSpace(a?.Nombre)))
            {
                throw new JsonException();
            }

            var colonias = datos.Asentamientos.Select(a => new Colonia(
                a.Nombre.Trim(), datos.Estado.Trim(), datos.Municipio.Trim(), Texto.Opcional(a.Ciudad)
            )).ToArray();

            cache.Set(clave, colonias, TimeSpan.FromHours(24));
            return colonias;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or OperationCanceledException or JsonException or IOException)
        {
            throw new ReglaException("El catálogo postal no está disponible. Captura el domicilio manualmente.", 503);
        }
    }
}
