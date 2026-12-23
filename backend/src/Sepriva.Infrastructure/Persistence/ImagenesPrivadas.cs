using Microsoft.Extensions.Configuration;
using Sepriva.Application.Configuracion;

namespace Sepriva.Infrastructure.Persistence;

public sealed class ImagenesPrivadas(IConfiguration config) : IImagenes
{
    private string Ruta(string key)
    {
        if (!Guid.TryParseExact(key, "N", out _)) throw ReglaException.NoExiste();
        var root = config["Archivos:Directorio"];
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
            throw new ReglaException("Falta configurar el directorio privado de imágenes.", 503);
        return Path.Combine(root, key + ".png");
    }

    public async Task<string> Guardar(byte[] contenido)
    {
        var key = Guid.NewGuid().ToString("N");
        var ruta = Ruta(key);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        await File.WriteAllBytesAsync(ruta, contenido);
        return key;
    }

    public Stream Abrir(string clave)
    {
        var ruta = Ruta(clave);
        return File.Exists(ruta) ? File.OpenRead(ruta) : throw ReglaException.NoExiste();
    }
}
