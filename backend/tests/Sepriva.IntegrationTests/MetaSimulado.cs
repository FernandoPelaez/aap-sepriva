using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sepriva.IntegrationTests;

// La implementación real de MetaCloud usa este transporte sin red durante las pruebas.
internal sealed class MetaSimulado : HttpMessageHandler
{
    public int Envios { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var uri = request.RequestUri!;
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        if (uri.Host == "lookaside.fbsbx.com") return new(HttpStatusCode.OK) { Content = new StringContent("Prueba") };
        Assert.Equal("graph.facebook.com", uri.Host);
        object resultado;
        if (uri.AbsolutePath.EndsWith("/messages"))
        {
            Envios++;
            var cuerpo = await request.Content!.ReadFromJsonAsync<JsonElement>(ct);
            Assert.True(Guid.TryParse(cuerpo.GetProperty("biz_opaque_callback_data").GetString(), out _));
            if (cuerpo.GetProperty("type").GetString() == "text")
            {
                var texto = cuerpo.GetProperty("text").GetProperty("body").GetString();
                if (texto == "incierto") throw new HttpRequestException();
                if (texto == "rechazo") return new(HttpStatusCode.BadRequest);
            }
            resultado = new { messages = new[] { new { id = "wamid.test." + Envios } } };
        }
        else if (uri.AbsolutePath.EndsWith("/media"))
        {
            Assert.IsType<MultipartFormDataContent>(request.Content);
            resultado = new { id = "103" };
        }
        else if (uri.AbsolutePath.EndsWith("/phone_numbers"))
            resultado = new { data = new[] { new { id = "101", display_phone_number = "00000" } } };
        else if (uri.AbsolutePath.EndsWith("/message_templates"))
            resultado = new { data = new[] { new { name = "prueba", status = "APPROVED", category = "UTILITY",
                language = "es", components = new[] { new { type = "BODY", text = "Prueba de utilidad" } } } } };
        else if (uri.AbsolutePath.EndsWith("/104"))
            resultado = new { mime_type = "text/plain", url = "https://lookaside.fbsbx.com/prueba" };
        else throw new InvalidOperationException("Petición inesperada");
        return new(HttpStatusCode.OK) { Content = JsonContent.Create(resultado) };
    }
}
