namespace Sepriva.Application.WhatsApp;

public sealed class DescargaMedios(IStore db, ICanal canal, IArchivosWa archivos, IActualizaciones cambios,
    Auditoria audit, TimeProvider reloj)
{
    public async Task<bool> Siguiente(CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow();
        // Reclamar un elemento por tiempo limitado permite recuperar trabajos interrumpidos.
        var a = await db.Transaction(async () =>
        {
            var archivo = await db.First(from f in db.Query<ArchivoWa>()
                join m in db.Query<MensajeWa>() on f.MensajeId equals m.Id
                join c in db.Query<ConversacionWa>() on m.ConversacionId equals c.Id
                join t in db.Query<ContactoWa>() on c.ContactoId equals t.Id
                where t.NumeroId == canal.NumeroId && f.Proximo <= ahora
                orderby f.Proximo select f);
            if (archivo != null) archivo.Proximo = ahora.AddMinutes(5);
            return archivo;
        });
        if (a == null) return false;
        a.Intentos++;
        try
        {
            var archivo = await canal.Descargar(new(a.MediaId!, a.Nombre, a.Tipo, a.Huella), ct);
            archivos.Validar(archivo, false);
            a.Clave = await archivos.Guardar(archivo.Contenido, ct);
            a.Bytes = archivo.Contenido.Length;
            a.Tipo = archivo.Tipo;
            a.Proximo = null;
        }
        catch (ReglaException)
        {
            a.Proximo = null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or UnauthorizedAccessException)
        {
            a.Proximo = a.Intentos >= 6 ? null : ahora.AddSeconds(10 * Math.Pow(3, a.Intentos - 1));
        }
        audit.Anotar("whatsapp.multimedia", "wa_archivos", a.Id,
            new { disponible = a.Clave.HasValue, a.Intentos }, 0);
        await db.Flush();
        if (a.Proximo == null) await cambios.Avisar();
        return true;
    }
}
