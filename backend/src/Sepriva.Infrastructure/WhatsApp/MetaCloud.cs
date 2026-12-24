using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Sepriva.Application.WhatsApp;

namespace Sepriva.Infrastructure.WhatsApp;

public sealed class MetaCloud(HttpClient http, IOptions<OpcionesMeta> opciones) : ICanal
{
    private readonly OpcionesMeta config = opciones.Value;
    public string NumeroId => config.NumeroId;
    public bool Configurado => config.Configurada;

    public async Task<Integracion> Verificar(CancellationToken ct)
    {
        if (!Configurado) return new(false, false, null, "WhatsApp no está configurado. Revisa la configuración segura del servidor.");
        try
        {
            var datos = await Consultar($"{config.CuentaId}/phone_numbers?fields=id,display_phone_number&limit=100", ct);
            var numero = datos.Lista("data").FirstOrDefault(t => t.Valor("id") == NumeroId).Valor("display_phone_number");
            return numero == "" ? new(true, false, null, "Revisa los identificadores del número y la cuenta en Meta.")
                : new(true, true, numero, "Número verificado en Meta. La recepción requiere un webhook HTTPS suscrito.");
        }
        catch (Exception e) when (ErrorRemoto(e))
        {
            return new(true, false, null, "No se pudo consultar Meta. Revisa la conexión, versión y permisos del token.");
        }
    }

    // Solo plantillas de utilidad preconfiguradas, sin parámetros ni acciones implícitas.
    public async Task<Plantilla?> Plantilla(bool documento, CancellationToken ct)
    {
        var nombre = documento ? config.PlantillaPdf : config.Plantilla;
        if (!Configurado || string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(config.Idioma)) return null;
        try
        {
            var datos = await Consultar($"{config.CuentaId}/message_templates?name={Uri.EscapeDataString(nombre)}&fields=name,status,category,language,components", ct);
            foreach (var p in datos.Lista("data"))
            {
                if (p.Valor("status") != "APPROVED" || p.Valor("category") != "UTILITY"
                    || p.Valor("name") != nombre || p.Valor("language") != config.Idioma) continue;
                var partes = p.Lista("components").ToArray();
                var texto = partes.FirstOrDefault(c => c.Valor("type") == "BODY").Valor("text");
                if (texto.Length == 0 || partes.Any(c => c.Valor("text").Contains("{{", StringComparison.Ordinal)
                    || c.Valor("type") is not ("HEADER" or "BODY" or "FOOTER"))) continue;
                var cabecera = partes.FirstOrDefault(c => c.Valor("type") == "HEADER");
                if (documento ? cabecera.Valor("format") != "DOCUMENT" : cabecera.ValueKind != JsonValueKind.Undefined) continue;
                var pie = partes.FirstOrDefault(c => c.Valor("type") == "FOOTER").Valor("text");
                return new(nombre, config.Idioma, pie == "" ? texto : texto + "\n" + pie, documento);
            }
            return null;
        }
        catch (Exception e) when (ErrorRemoto(e)) { throw new ReglaException("No se pudo verificar la plantilla en Meta.", 503); }
    }

    public async Task<Resultado> Enviar(Respuesta solicitud, CancellationToken ct)
    {
        var publicado = false;
        try
        {
            object? documento = null;
            if (solicitud.Pdf is { } pdf)
            {
                using var datos = new MultipartFormDataContent();
                datos.Add(new StringContent("whatsapp"), "messaging_product");
                datos.Add(new StringContent("application/pdf"), "type");
                var binario = new ByteArrayContent(pdf.Contenido);
                binario.Headers.ContentType = new("application/pdf");
                datos.Add(binario, "file", pdf.Nombre);
                using var subida = await Peticion(HttpMethod.Post, $"{NumeroId}/media", datos, ct);
                if (!subida.IsSuccessStatusCode) return new("error");
                var id = (await Json(subida, ct)).Valor("id");
                if (id.Length == 0) return new("error");
                documento = new { id, filename = pdf.Nombre };
            }

            var payload = new Dictionary<string, object>
            {
                ["messaging_product"] = "whatsapp", ["to"] = solicitud.Destino,
                ["biz_opaque_callback_data"] = solicitud.Solicitud.ToString("D")
            };
            if (solicitud.Plantilla is { } p)
            {
                payload["type"] = "template";
                object[] components = documento == null ? [] : [new { type = "header",
                    parameters = new[] { new { type = "document", document = documento } } }];
                payload["template"] = new { name = p.Nombre, language = new { code = p.Idioma }, components };
            }
            else if (documento != null)
            {
                payload["type"] = "document";
                var campos = JsonSerializer.SerializeToElement(documento);
                payload["document"] = new { id = campos.Valor("id"), filename = solicitud.Pdf!.Nombre, caption = solicitud.Texto };
            }
            else
            {
                payload["type"] = "text";
                payload["text"] = new { body = solicitud.Texto, preview_url = false };
            }

            // Un POST sin confirmación puede haber sido aceptado. Nunca se reenvía automáticamente.
            publicado = true;
            using var r = await Peticion(HttpMethod.Post, $"{NumeroId}/messages", JsonContent.Create(payload), ct);
            if (!r.IsSuccessStatusCode) return new((int)r.StatusCode is >= 500 or 408 ? "incierto" : "error");
            var externo = (await Json(r, ct)).Lista("messages").FirstOrDefault().Valor("id");
            return externo.Length is > 0 and <= 512 ? new("aceptado", externo) : new("incierto");
        }
        catch (Exception e) when (ErrorRemoto(e)) { return new(publicado ? "incierto" : "error"); }
    }

    public async Task<ArchivoLocal> Descargar(Adjunto archivo, CancellationToken ct)
    {
        try
        {
            var meta = await Consultar($"{archivo.MediaId}?phone_number_id={NumeroId}", ct);
            if (!Uri.TryCreate(meta.Valor("url"), UriKind.Absolute, out var uri) || uri.Scheme != "https" ||
                !uri.IsDefaultPort || uri.UserInfo.Length > 0 || uri.Host != "lookaside.fbsbx.com")
                throw new ReglaException("Origen multimedia no autorizado.");
            var tipo = meta.Valor("mime_type").Split(';')[0].Trim().ToLowerInvariant();
            if (tipo != archivo.Tipo && archivo.Tipo != "application/octet-stream") throw new ReglaException("Formato distinto al anunciado.");
            using var peticion = new HttpRequestMessage(HttpMethod.Get, uri);
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.Token);
            using var plazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            plazo.CancelAfter(TimeSpan.FromSeconds(90));
            using var r = await http.SendAsync(peticion, HttpCompletionOption.ResponseHeadersRead, plazo.Token);
            r.EnsureSuccessStatusCode();
            await r.Content.LoadIntoBufferAsync(ArchivosPrivados.Limite(tipo), plazo.Token);
            var bytes = await r.Content.ReadAsByteArrayAsync(plazo.Token);
            var hash = System.Security.Cryptography.SHA256.HashData(bytes);
            var anunciado = archivo.Huella ?? meta.Valor("sha256");
            if (!string.IsNullOrEmpty(anunciado) && anunciado != Convert.ToBase64String(hash)
                && !string.Equals(anunciado, Convert.ToHexString(hash), StringComparison.OrdinalIgnoreCase))
                throw new ReglaException("La integridad del archivo no coincide.");
            return new(archivo.Nombre, tipo, bytes);
        }
        catch (JsonException) { throw new HttpRequestException("Respuesta multimedia no válida."); }
    }

    private async Task<JsonElement> Consultar(string ruta, CancellationToken ct)
    {
        using var r = await Peticion(HttpMethod.Get, ruta, null, ct);
        r.EnsureSuccessStatusCode();
        return await Json(r, ct);
    }

    private async Task<HttpResponseMessage> Peticion(HttpMethod metodo, string ruta, HttpContent? cuerpo, CancellationToken ct)
    {
        using var peticion = new HttpRequestMessage(metodo, $"https://graph.facebook.com/{config.Version}/{ruta}") { Content = cuerpo };
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.Token);
        return await http.SendAsync(peticion, ct);
    }

    private static Task<JsonElement> Json(HttpResponseMessage r, CancellationToken ct) => r.Content.ReadFromJsonAsync<JsonElement>(ct);
    private static bool ErrorRemoto(Exception e) => e is HttpRequestException or OperationCanceledException or JsonException or IOException;
}
