using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Sepriva.Application.Personal;
using Sepriva.Domain.Rules;
using Sepriva.Infrastructure.Postal;

namespace Sepriva.IntegrationTests;

public class CodigosPostalesTests
{
    private sealed class Proveedor(HttpStatusCode estado, string respuesta) : HttpMessageHandler
    {
        public int Consultas { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Consultas++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://postali.app/api/v1/mx/cp/01030", request.RequestUri?.AbsoluteUri);
            Assert.Null(request.Content);
            Assert.False(request.Headers.Contains("Cookie"));
            return Task.FromResult(new HttpResponseMessage(estado)
            {
                Content = new StringContent(respuesta, Encoding.UTF8, "application/json")
            });
        }
    }

    private static HttpClient Cliente(Proveedor proveedor)
    {
        return new HttpClient(proveedor)
        {
            BaseAddress = new Uri("https://postali.app/api/v1/mx/cp/")
        };
    }

    [Fact]
    public async Task ConsultaSoloElCodigoYReutilizaLasColonias()
    {
        const string datos = """
            {
              "cp": "01030", "estado": "Ciudad de México", "municipio": "Álvaro Obregón",
              "asentamientos": [
                { "nombre": "Florida", "ciudad": null },
                { "nombre": "Axotla", "ciudad": "Ciudad de México" },
                { "nombre": "Axotla", "ciudad": "Ciudad de México" }
              ]
            }
            """;
        var proveedor = new Proveedor(HttpStatusCode.OK, datos);
        using var http = Cliente(proveedor);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servicio = new CodigosPostales(new Postali(http, cache));

        foreach (var codigo in new[] { "1234", "１２３４５", "123456", "0A100" })
        {
            var error = await Assert.ThrowsAsync<ReglaException>(() => servicio.Consultar(codigo, default));
            Assert.Equal(400, error.Status);
        }

        Assert.Equal(0, proveedor.Consultas);
        var resultados = await servicio.Consultar("01030", default);
        Assert.Equal(2, resultados.Count);
        Assert.Equal(new Colonia("Axotla", "Ciudad de México", "Álvaro Obregón", "Ciudad de México"), resultados[0]);
        Assert.Null(resultados[1].Ciudad);
        Assert.Equal(resultados, await servicio.Consultar("01030", default));
        Assert.Equal(1, proveedor.Consultas);
    }

    [Theory]
    [InlineData(429, "")]
    [InlineData(503, "")]
    [InlineData(200, "{")]
    [InlineData(200, "{}")]
    public async Task FallaDelProveedorPermiteCapturaManual(int estado, string cuerpo)
    {
        using var http = Cliente(new Proveedor((HttpStatusCode)estado, cuerpo));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servicio = new CodigosPostales(new Postali(http, cache));
        var error = await Assert.ThrowsAsync<ReglaException>(() => servicio.Consultar("01030", default));

        Assert.Equal(503, error.Status);
        Assert.Contains("manualmente", error.Message);
    }
}
