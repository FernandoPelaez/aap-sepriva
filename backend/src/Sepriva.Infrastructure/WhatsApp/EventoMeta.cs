using System.Text.Json;
using Sepriva.Application.WhatsApp;

namespace Sepriva.Infrastructure.WhatsApp;

public static class EventoMeta
{
    internal static JsonElement Campo(this JsonElement e, string nombre) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nombre, out var v) ? v : default;

    internal static string Valor(this JsonElement e, string nombre) =>
        e.Campo(nombre).ValueKind is JsonValueKind.String or JsonValueKind.Number ?
            e.Campo(nombre).ToString().Replace("\0", "").Trim() : "";

    internal static IEnumerable<JsonElement> Lista(this JsonElement e, string nombre) =>
        e.Campo(nombre).ValueKind == JsonValueKind.Array ? e.Campo(nombre).EnumerateArray() : [];

    private static string? Opcional(string s, int max) => s.Length == 0 ? null : s[..Math.Min(s.Length, max)];
    private static DateTimeOffset Fecha(JsonElement e) =>
        long.TryParse(e.Valor("timestamp"), out var fecha) && fecha is > 0 and < 253402300800
            ? DateTimeOffset.FromUnixTimeSeconds(fecha) : throw new ReglaException("Fecha de evento inválida.", 400);

    public static Lote Leer(ReadOnlyMemory<byte> contenido, OpcionesMeta config)
    {
        using var documento = JsonDocument.Parse(contenido);
        var raiz = documento.RootElement;
        if (raiz.Valor("object") != "whatsapp_business_account") throw new ReglaException("Evento desconocido.", 400);
        var lote = new Lote([], []);
        foreach (var entrada in raiz.Lista("entry").Where(x => x.Valor("id") == config.CuentaId))
        foreach (var cambio in entrada.Lista("changes").Where(x => x.Valor("field") == "messages"))
        {
            var v = cambio.Campo("value");
            if (v.Campo("metadata").Valor("phone_number_id") != config.NumeroId) continue;
            foreach (var m in v.Lista("messages")) lote.Entradas.Add(Mensaje(m, v));
            foreach (var s in v.Lista("statuses"))
            {
                var estado = s.Valor("status") switch
                {
                    "sent" => "enviado", "delivered" => "entregado", "read" => "leido", "failed" => "error", _ => null
                };
                if (estado == null || s.Valor("id").Length is 0 or > 512) continue;
                lote.Cambios.Add(new(s.Valor("id"), estado, Fecha(s),
                    int.TryParse(s.Lista("errors").FirstOrDefault().Valor("code"), out var codigo) ? codigo : null,
                    Guid.TryParse(s.Valor("biz_opaque_callback_data"), out var solicitud) ? solicitud : null));
            }
        }
        return lote;
    }

    private static Entrada Mensaje(JsonElement m, JsonElement valor)
    {
        var origen = m.Valor("from");
        if (origen.Length is < 5 or > 24 || !origen.All(char.IsAsciiDigit) || m.Valor("id").Length is 0 or > 512)
            throw new ReglaException("Falta la identidad del mensaje.", 400);
        var nombre = valor.Lista("contacts").FirstOrDefault(t => t.Valor("wa_id") == origen).Campo("profile").Valor("name");
        var tipo = Opcional(m.Valor("type"), 80) ?? "unknown";
        var contenido = m.Campo(tipo);
        var referencia = tipo == "reaction" ? contenido.Valor("message_id") : m.Campo("context").Valor("id");
        var etiqueta = tipo switch
        {
            "image" => "Imagen", "audio" => contenido.Campo("voice").ValueKind == JsonValueKind.True ? "Nota de voz" : "Audio",
            "video" => "Video", "sticker" => "Sticker", "document" => "Documento", _ => null
        };
        Adjunto? archivo = null;
        string texto;
        if (etiqueta != null)
        {
            var medio = contenido.Valor("id");
            var mime = contenido.Valor("mime_type").Split(';')[0].Trim().ToLowerInvariant();
            var nombreArchivo = NombreSeguro(contenido.Valor("filename"), etiqueta);
            if (medio.Length is > 0 and <= 128 && medio.All(char.IsAsciiDigit))
                archivo = new(medio, nombreArchivo, Opcional(mime, 150) ?? "application/octet-stream",
                    Opcional(contenido.Valor("sha256"), 100));
            texto = Unir(etiqueta, contenido.Valor("caption"), archivo == null ? "Archivo no disponible" : "");
        }
        else texto = tipo switch
        {
            "text" => contenido.Valor("body"),
            "location" => Unir("Ubicación", contenido.Valor("name"), contenido.Valor("address"),
                contenido.Valor("latitude"), contenido.Valor("longitude")),
            "contacts" => string.Join("\n", m.Lista("contacts").Select(t => Unir("Contacto",
                t.Campo("name").Valor("formatted_name"), string.Join(", ", t.Lista("phones").Select(p => p.Valor("phone"))),
                string.Join(", ", t.Lista("emails").Select(p => p.Valor("email")))))),
            "reaction" => Opcional(contenido.Valor("emoji"), 80) is { } emoji ? "Reacción " + emoji : "Reacción retirada",
            "interactive" => Unir("Respuesta", contenido.Campo(contenido.Valor("type")).Valor("title"),
                contenido.Campo(contenido.Valor("type")).Valor("body")),
            "button" => contenido.Valor("text"),
            "system" => contenido.Valor("body"),
            "order" => Unir("Pedido", contenido.Valor("text")),
            _ => "Mensaje de tipo " + tipo + " sin vista previa"
        };
        return new(origen, Opcional(nombre, 200), m.Valor("id"), Fecha(m), tipo,
            string.IsNullOrWhiteSpace(texto) ? "Mensaje de tipo " + tipo : texto, Opcional(referencia, 512), archivo);
    }

    private static string Unir(params string[] textos) => string.Join(" · ", textos.Where(t => t.Length > 0));

    public static string NombreSeguro(string nombre, string defecto)
    {
        var valor = new string(nombre.Where(c => char.IsLetterOrDigit(c) || c is ' ' or '_' or '.' or '-').Take(190).ToArray()).Trim(' ', '.');
        return valor.Length == 0 ? defecto : valor;
    }
}
