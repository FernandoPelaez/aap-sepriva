using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using static Sepriva.IntegrationTests.Entorno;

namespace Sepriva.IntegrationTests;

internal static class Comunicacion
{
    private const string Ruta = "/api/whatsapp/webhook";

    public static async Task Verificar(Entorno app, HttpClient client, DateOnly hoy)
    {
        var pdf = await Documentos(client, hoy);
        using var web = app.CreateClient();
        var reto = Ruta + "?hub.mode=subscribe&hub.challenge=123&hub.verify_token=";
        Assert.Equal(HttpStatusCode.Forbidden, (await web.GetAsync(reto)).StatusCode);
        Assert.Equal("123", await web.GetStringAsync(reto + app.Secreto));
        Assert.Equal(HttpStatusCode.Unauthorized, (await web.GetAsync("/api/whatsapp/avisos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await web.GetAsync("/api/whatsapp/tiempo-real")).StatusCode);
        var config = await Get(client, "whatsapp/configuracion");
        Assert.True(config.GetProperty("disponible").GetBoolean());
        Assert.DoesNotContain(app.Secreto, config.ToString());

        async Task Evento(object[] mensajes, object[] estados, bool valido = true)
        {
            var valor = new { metadata = new { phone_number_id = "101" }, messages = mensajes, statuses = estados };
            var lote = new { id = "102", changes = new[] { new { field = "messages", value = valor } } };
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new { @object = "whatsapp_business_account", entry = new[] { lote } });
            var firma = HMACSHA256.HashData(Encoding.UTF8.GetBytes(valido ? app.Secreto : ""), bytes);
            using var r = new HttpRequestMessage(HttpMethod.Post, Ruta) { Content = new ByteArrayContent(bytes) };
            r.Headers.Add("X-Hub-Signature-256", "sha256=" + Convert.ToHexString(firma));
            var salida = await web.SendAsync(r);
            Assert.Equal(valido ? HttpStatusCode.OK : HttpStatusCode.Forbidden, salida.StatusCode);
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var texto = new { from = "00001", id = "m1", type = "text", timestamp, text = new { body = "Contenido privado" } };
        object[] recibidos = [texto, new { texto.from, id = "m2", type = "document", timestamp,
            document = new { id = "104", mime_type = "text/plain", filename = "../../prueba.txt" } },
            texto with { from = "00002", id = "m3", timestamp = timestamp - 90000, type = "otro" }];
        await Evento(recibidos, [], false);
        Assert.Equal(0, (await Get(client, "whatsapp/avisos")).GetProperty("total").GetInt32());
        await Task.WhenAll(Evento(recibidos, []), Evento(recibidos, []));
        await Evento(recibidos, []);
        var chats = (await Get(client, "whatsapp/conversaciones")).GetProperty("datos").GetProperty("items");
        Assert.Equal(2, chats.GetArrayLength());
        Assert.Equal(2, chats[0].GetProperty("pendientes").GetInt32());
        var actual = "whatsapp/conversaciones/" + chats[0].GetProperty("id");
        var cerrado = "whatsapp/conversaciones/" + chats[1].GetProperty("id");
        var historial = (await Get(client, actual)).GetProperty("items");
        Assert.Equal(2, historial.GetArrayLength());
        var medio = historial[0].GetProperty("archivo");
        Assert.DoesNotContain("/", medio.GetProperty("nombre").GetString());
        for (var i = 0; !medio.GetProperty("disponible").GetBoolean() && i < 30; i++)
        {
            await Task.Delay(250);
            medio = (await Get(client, actual)).GetProperty("items")[0].GetProperty("archivo");
        }
        Assert.Equal("Prueba", await client.GetStringAsync("/api/whatsapp/archivos/" + medio.GetProperty("id")));
        (await client.PostAsync("/api/" + actual + "/leer?hasta=" + historial[0].GetProperty("id"), null)).EnsureSuccessStatusCode();
        var avisos = await Get(client, "whatsapp/avisos");
        Assert.Equal(3, avisos.GetProperty("total").GetInt32());
        var aviso = avisos.GetProperty("avisos").GetProperty("items")[0].GetProperty("id");
        (await client.PostAsync("/api/whatsapp/avisos/leer?id=" + aviso, null)).EnsureSuccessStatusCode();
        Assert.Equal(2, (await Get(client, "whatsapp/avisos")).GetProperty("total").GetInt32());
        (await client.PostAsync("/api/whatsapp/avisos/leer", null)).EnsureSuccessStatusCode();
        Assert.Equal(0, (await Get(client, "whatsapp/avisos")).GetProperty("total").GetInt32());
        chats = (await Get(client, "whatsapp/conversaciones")).GetProperty("datos").GetProperty("items");
        Assert.Equal(0, chats[0].GetProperty("pendientes").GetInt32());
        Assert.Equal(1, chats[1].GetProperty("pendientes").GetInt32());

        var solicitud = Guid.NewGuid();
        await Enviar(client, actual, "aceptado", "Respuesta", solicitud);
        await Enviar(client, actual, "aceptado", "Respuesta", solicitud);
        Assert.Equal(1, app.Meta.Envios);
        var estado = new { id = "wamid.test.1", status = "read", timestamp };
        await Evento([], [estado, estado with { status = "sent" }, estado]);
        Assert.Contains((await Get(client, actual)).GetProperty("items").EnumerateArray(),
            m => m.GetProperty("estado").GetString() == "leido");
        await Enviar(client, actual, "aceptado", pdf: pdf);
        await Enviar(client, actual, null, pdf: [1, 2, 3]);
        await Enviar(client, actual, "error", "rechazo");
        await Enviar(client, actual, "incierto", "incierto");
        await Enviar(client, cerrado, null, "Fuera de plazo");
        await Enviar(client, cerrado, null, plantilla: true);
        await Enviar(client, cerrado, "aceptado", plantilla: true, consentimiento: true);
        Assert.Equal(5, app.Meta.Envios);
        Assert.DoesNotContain("Contenido privado", (await Get(client, "auditoria")).ToString());
    }

    private static async Task Enviar(HttpClient client, string chat, string? esperado, string texto = "",
        Guid? solicitud = null, byte[]? pdf = null, bool plantilla = false, bool consentimiento = false)
    {
        using var cuerpo = new MultipartFormDataContent();
        cuerpo.Add(new StringContent((solicitud ?? Guid.NewGuid()).ToString()), "solicitud");
        cuerpo.Add(new StringContent(texto), "texto");
        if (plantilla) cuerpo.Add(new StringContent("prueba"), "plantilla");
        cuerpo.Add(new StringContent(consentimiento.ToString()), "consentimiento");
        if (pdf != null)
        {
            var contenido = new ByteArrayContent(pdf);
            contenido.Headers.ContentType = new("application/pdf");
            cuerpo.Add(contenido, "pdf", "lista.pdf");
        }
        var r = await client.PostAsync("/api/" + chat + "/enviar", cuerpo);
        if (esperado == null) Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        else
        {
            Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
            Assert.Equal(esperado, (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("estado").GetString());
        }
    }

    private static async Task<byte[]> Documentos(HttpClient cliente, DateOnly hoy)
    {
        var ruta = $"/api/asistencias/pdf?desde={hoy:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}&estado=";
        byte[] bytes = [];
        foreach (var filtro in new[] { "asistencia&jornada=diurna", "asistencia&jornada=nocturna", "falta" })
        {
            var r = await cliente.GetAsync(ruta + filtro);
            r.EnsureSuccessStatusCode();
            Assert.True(r.Headers.CacheControl?.NoStore);
            Assert.Equal("application/pdf", r.Content.Headers.ContentType?.MediaType);
            bytes = await r.Content.ReadAsByteArrayAsync();
            Assert.True(bytes.AsSpan().StartsWith("%PDF-"u8));
        }
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync(ruta + "falta&buscar=Inexistente")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.GetAsync(ruta + "asistencia")).StatusCode);
        return bytes;
    }
}
