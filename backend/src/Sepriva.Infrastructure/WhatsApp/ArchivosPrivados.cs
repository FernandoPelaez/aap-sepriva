using System.IO.Compression;
using Microsoft.Extensions.Configuration;
using PdfSharp.Pdf.IO;
using Sepriva.Application.WhatsApp;

namespace Sepriva.Infrastructure.WhatsApp;

public sealed class ArchivosPrivados(IConfiguration config) : IArchivosWa
{
    public const int MaxPdf = 100 * 1024 * 1024;
    public static int Limite(string tipo) => tipo switch
    {
        "image/jpeg" or "image/png" => 5 * 1024 * 1024,
        "image/webp" => 500 * 1024,
        _ when tipo.StartsWith("audio/") || tipo.StartsWith("video/") => 16 * 1024 * 1024,
        _ => MaxPdf
    };

    // El remitente no elige la extensión que abrirá el sistema operativo.
    public static string NombreDescarga(string nombre, string tipo)
    {
        var extension = tipo switch
        {
            "application/pdf" => ".pdf", "text/plain" => ".txt",
            "image/jpeg" => ".jpg", "image/png" => ".png", "image/webp" => ".webp",
            "audio/ogg" => ".ogg", "audio/amr" => ".amr", "audio/mpeg" => ".mp3",
            "audio/aac" => ".aac", "audio/mp4" => ".m4a", "video/mp4" => ".mp4", "video/3gpp" => ".3gp",
            "application/msword" => ".doc", "application/vnd.ms-excel" => ".xls",
            "application/vnd.ms-powerpoint" => ".ppt",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => ".docx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => ".xlsx",
            "application/vnd.openxmlformats-officedocument.presentationml.presentation" => ".pptx",
            _ => ".bin"
        };
        var seguro = EventoMeta.NombreSeguro(nombre, "Archivo");
        return Path.GetFileNameWithoutExtension(seguro).Replace('.', '_') + extension;
    }

    private string Ruta(Guid clave)
    {
        var raiz = config["Archivos:Directorio"];
        if (string.IsNullOrEmpty(raiz) || !Path.IsPathFullyQualified(raiz))
            throw new IOException("Falta la ubicación de almacenamiento privado.");
        return Path.Combine(raiz, "whatsapp", clave.ToString("N"));
    }

    public async Task<Guid> Guardar(byte[] contenido, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var ruta = Ruta(id);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        await using var flujo = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true);
        await flujo.WriteAsync(contenido, ct);
        return id;
    }

    public Stream Abrir(Guid clave)
    {
        var ruta = Ruta(clave);
        return File.Exists(ruta) ? File.OpenRead(ruta) : throw ReglaException.NoExiste();
    }

    public void Validar(ArchivoLocal archivo, bool envio)
    {
        if (envio && (archivo.Tipo != "application/pdf" || !archivo.Nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)))
            throw new ReglaException("Selecciona un archivo PDF.");
        var b = archivo.Contenido.AsSpan();
        if (b.Length == 0 || b.Length > Limite(archivo.Tipo))
            throw new ReglaException("Revisa el tamaño del archivo. El máximo para PDF es de 100 MB.");
        bool valido;
        try
        {
            valido = archivo.Tipo switch
            {
                "application/pdf" => Pdf(archivo.Contenido),
                "image/jpeg" => b.StartsWith(new byte[] { 255, 216, 255 }),
                "image/png" => b.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                "image/webp" => b.StartsWith("RIFF"u8) && b.Length > 12 && b[8..].StartsWith("WEBP"u8),
                "video/mp4" or "video/3gpp" or "audio/mp4" => b.Length > 12 && b[4..].StartsWith("ftyp"u8),
                "audio/ogg" => b.StartsWith("OggS"u8),
                "audio/amr" => b.StartsWith("#!AMR"u8),
                "audio/mpeg" or "audio/aac" => b.StartsWith("ID3"u8) || b.Length > 2 && b[0] == 255 && (b[1] & 224) == 224,
                "text/plain" => !b.Contains((byte)0),
                "application/msword" or "application/vnd.ms-excel" or "application/vnd.ms-powerpoint" =>
                    b.StartsWith(new byte[] { 208, 207, 17, 224, 161, 177, 26, 225 })
                    && b.IndexOf(System.Text.Encoding.Unicode.GetBytes("_VBA_PROJECT")) < 0,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document" or
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" or
                "application/vnd.openxmlformats-officedocument.presentationml.presentation" => Office(archivo.Contenido),
                _ => false
            };
        }
        catch (Exception e) when (e is not OutOfMemoryException) { valido = false; }
        if (!valido) throw new ReglaException("Archivo inválido, protegido o incompatible. Revisa el formato y el contenido.");
    }

    private static bool Office(byte[] datos)
    {
        using var zip = new ZipArchive(new MemoryStream(datos), ZipArchiveMode.Read);
        return zip.GetEntry("[Content_Types].xml") != null && zip.Entries.Count < 10000
            && zip.Entries.Sum(e => e.Length) < 512L * 1024 * 1024
            && !zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase));
    }

    private static bool Pdf(byte[] datos)
    {
        var b = datos.AsSpan();
        if (!b.StartsWith("%PDF-"u8) || b[Math.Max(0, b.Length - 1024)..].IndexOf("%%EOF"u8) < 0) return false;
        foreach (var token in new[] { "/JavaScript", "/JS", "/Launch", "/EmbeddedFile", "/RichMedia" })
            if (b.IndexOf(System.Text.Encoding.ASCII.GetBytes(token)) >= 0) return false;
        using var doc = PdfReader.Open(new MemoryStream(datos), PdfDocumentOpenMode.Import);
        return doc.PageCount > 0;
    }
}
