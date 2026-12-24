using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Sepriva.Domain.Rules;
using Sepriva.Infrastructure.WhatsApp;

namespace Sepriva.IntegrationTests;

public sealed class ContenidoTests
{
    [Theory]
    [InlineData("image", "image/jpeg", "Imagen")]
    [InlineData("audio", "audio/ogg; codecs=opus", "Nota de voz")]
    [InlineData("audio", "audio/mpeg", "Audio")]
    [InlineData("video", "video/mp4", "Video")]
    [InlineData("sticker", "image/webp", "Sticker")]
    [InlineData("document", "application/pdf", "Documento")]
    public void ReconoceAdjuntoYRespuesta(string tipo, string mime, string etiqueta)
    {
        var contenido = new { id = "104", mime_type = mime, voice = mime.StartsWith("audio/ogg") };
        var mensaje = Assert.Single(Leer(tipo, contenido).Entradas);
        Assert.Equal(etiqueta, mensaje.Texto);
        Assert.Equal("anterior", mensaje.Referencia);
        Assert.Equal(mime.Split(';')[0], mensaje.Archivo?.Tipo);
    }

    [Fact]
    public void RepresentaContactosUbicacionesReaccionesYContenidoSinVisor()
    {
        var contacto = new { name = new { formatted_name = "Prueba" }, phones = new[] { new { phone = "00000" } } };
        Assert.Contains("Prueba · 00000", Leer("contacts", new[] { contacto }).Entradas[0].Texto);
        Assert.Contains("Ubicación · 1 · 2", Leer("location", new { latitude = 1, longitude = 2 }).Entradas[0].Texto);
        Assert.Equal("otro", Leer("reaction", new { message_id = "otro", emoji = "👍" }).Entradas[0].Referencia);
        Assert.Contains("sin vista previa", Leer("desconocido", new { }).Entradas[0].Texto);
        Assert.Empty(Leer("text", new { body = "prueba" }, "999").Entradas);
    }

    [Fact]
    public void RechazaArchivosFalsosYExtensionesEjecutables()
    {
        var archivos = new ArchivosPrivados(new ConfigurationBuilder().Build());
        Assert.Throws<ReglaException>(() => archivos.Validar(new("falso.pdf", "application/pdf", "%PDF-1.7 /JavaScript %%EOF"u8.ToArray()), true));
        Assert.Throws<ReglaException>(() => archivos.Validar(new("falso.png", "image/png", [1, 2]), false));
        Assert.Throws<ReglaException>(() => archivos.Validar(new("texto", "text/plain", "texto"u8.ToArray()), true));
        Assert.Equal("pago_pdf.txt", ArchivosPrivados.NombreDescarga("../../pago.pdf.exe", "text/plain"));
        Assert.False(new OpcionesMeta().Configurada);
    }

    private static Sepriva.Application.WhatsApp.Lote Leer(string tipo, object contenido, string numero = "101")
    {
        var mensaje = new Dictionary<string, object>
        {
            ["from"] = "00001", ["type"] = tipo, ["id"] = "unico", ["timestamp"] = "1234",
            ["context"] = new { id = "anterior" }, [tipo] = contenido
        };
        var value = new { metadata = new { phone_number_id = numero }, messages = new[] { mensaje } };
        var entrada = new { id = "102", changes = new[] { new { field = "messages", value } } };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { @object = "whatsapp_business_account", entry = new[] { entrada } });
        return EventoMeta.Leer(bytes, new OpcionesMeta { NumeroId = "101", CuentaId = "102" });
    }
}
