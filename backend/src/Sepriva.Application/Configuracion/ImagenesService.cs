using System.Buffers.Binary;

namespace Sepriva.Application.Configuracion;

public interface IImagenes
{
    Task<string> Guardar(byte[] contenido);
    Stream Abrir(string clave);
}

public sealed class ImagenesService(IStore db, Auditoria audit, IImagenes archivos)
{
    public async Task<Stream> Leer(long? empleadoId)
    {
        var key = empleadoId.HasValue ? (await Empleado(empleadoId.Value)).Fotografia : (await Empresa()).Logotipo;
        if (key is null) throw ReglaException.NoExiste();
        if (empleadoId.HasValue)
        {
            audit.Anotar("foto.consultar", "empleados", empleadoId);
            await db.Flush();
        }
        return archivos.Abrir(key);
    }

    public Task<long> Guardar(long? empleadoId, byte[] png)
    {
        if (png.Length is < 45 or > 1048576 || !png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
            || !png.AsSpan(12, 4).SequenceEqual("IHDR"u8)
            || BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16)) is < 1 or > 1600
            || BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20)) is < 1 or > 1600
            || !png.AsSpan(png.Length - 8, 4).SequenceEqual("IEND"u8))
            throw new ReglaException("Se requiere una imagen PNG de hasta 1 MB y 1600 píxeles por lado.");

        return db.Transaction(async () =>
        {
            if (empleadoId.HasValue)
            {
                var e = await Empleado(empleadoId.Value);
                e.Fotografia = await archivos.Guardar(png);
                audit.Anotar("foto.actualizar", "empleados", e.Id);
                return e.Id;
            }
            var empresa = await Empresa();
            empresa.Logotipo = await archivos.Guardar(png);
            audit.Anotar("logo.actualizar", "empresa", empresa.Id);
            return empresa.Id;
        });
    }

    private async Task<Empleado> Empleado(long id) => await db.First(db.Query<Empleado>().Where(e => e.Id == id))
        ?? throw ReglaException.NoExiste();
    private async Task<Empresa> Empresa() => await db.First(db.Query<Empresa>()) ?? throw ReglaException.NoExiste();
}
