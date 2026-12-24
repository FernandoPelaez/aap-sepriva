using Sepriva.Application.Seguridad;

namespace Sepriva.Application.WhatsApp;

public sealed class Recepcion(IStore db, ICanal canal, TimeProvider reloj, Auditoria audit, IActualizaciones cambios)
{
    // El webhook se confirma solo después del commit. Si Meta lo reenvía, cada elemento es idempotente.
    public async Task Procesar(Lote lote)
    {
        if (lote.Entradas.Count + lote.Cambios.Count == 0) return;
        var nuevo = await db.TransaccionIdempotente(async () =>
        {
            var modificado = false;
            var receptores = lote.Entradas.Count == 0 ? [] : await Receptores();
            foreach (var entrada in lote.Entradas) modificado |= await Recibir(entrada, receptores);
            foreach (var cambio in lote.Cambios) modificado |= await Estado(cambio);
            return modificado;
        });
        if (nuevo) await cambios.Avisar();
    }

    private sealed record Receptor(long Id, bool Aviso);
    private Task<List<Receptor>> Receptores()
    {
        var accesos = from rp in db.Query<RolPermiso>()
                     join p in db.Query<Permiso>() on rp.PermisoId equals p.Id select new { rp.RolId, p.Codigo };
        return db.List(from u in db.Query<Usuario>()
            where u.Activo && accesos.Any(p => p.RolId == u.RolId && p.Codigo == Accesos.Conversaciones)
            select new Receptor(u.Id, accesos.Any(p => p.RolId == u.RolId && p.Codigo == Accesos.Notificaciones)));
    }

    private async Task<bool> Recibir(Entrada e, List<Receptor> receptores)
    {
        if (await db.Any(db.Query<MensajeWa>().Where(m => m.Externo == e.Externo))) return false;
        var t = await db.First(db.Query<ContactoWa>().Where(x => x.NumeroId == canal.NumeroId && x.Telefono == e.Telefono));
        if (t == null)
        {
            t = new ContactoWa { NumeroId = canal.NumeroId, Telefono = e.Telefono };
            db.Add(t);
            await db.Flush();
        }
        if (!string.IsNullOrWhiteSpace(e.Nombre)) t.Nombre = e.Nombre;
        var c = await db.First(db.Query<ConversacionWa>().Where(c => c.ContactoId == t.Id));
        if (c == null)
        {
            c = new ConversacionWa { ContactoId = t.Id, Actividad = e.Fecha, UltimaEntrada = e.Fecha };
            db.Add(c);
            await db.Flush();
        }
        if (c.Actividad < e.Fecha) c.Actividad = e.Fecha;
        if (c.UltimaEntrada < e.Fecha) c.UltimaEntrada = e.Fecha;
        var mensaje = new MensajeWa { ConversacionId = c.Id, Externo = e.Externo, Estado = "recibido",
            Fecha = e.Fecha, ActualizadoEn = reloj.GetUtcNow(), Tipo = e.Tipo, Texto = e.Texto, Referencia = e.Referencia };
        db.Add(mensaje);
        await db.Flush();
        if (e.Archivo is { } a)
            db.Add(new ArchivoWa { MensajeId = mensaje.Id, MediaId = a.MediaId, Nombre = a.Nombre, Tipo = a.Tipo,
                Huella = a.Huella, Proximo = reloj.GetUtcNow() });
        foreach (var r in receptores)
            db.Add(new LecturaWa { UsuarioId = r.Id, MensajeId = mensaje.Id, Aviso = r.Aviso });
        audit.Anotar("whatsapp.recibir", "wa_mensajes", mensaje.Id, new { mensaje.Estado }, 0);
        return true;
    }

    private async Task<bool> Estado(Cambio e)
    {
        if (await db.Any(db.Query<EventoWa>().Where(x => x.NumeroId == canal.NumeroId &&
            x.Externo == e.Externo && x.Estado == e.Estado && x.Fecha == e.Fecha))) return false;
        db.Add(new EventoWa { NumeroId = canal.NumeroId, Externo = e.Externo, Fecha = e.Fecha,
            Estado = e.Estado, Codigo = e.Codigo });
        var m = await db.First(from mensaje in db.Query<MensajeWa>()
            join c in db.Query<ConversacionWa>() on mensaje.ConversacionId equals c.Id
            join t in db.Query<ContactoWa>() on c.ContactoId equals t.Id
            where t.NumeroId == canal.NumeroId && mensaje.UsuarioId != null &&
                (mensaje.Externo == e.Externo || (e.Solicitud != null && mensaje.Solicitud == e.Solicitud && mensaje.Externo == null))
            select mensaje);
        if (m != null)
        {
            m.Externo = e.Externo;
            m.Confirmar(e.Estado, e.Fecha);
            audit.Anotar("whatsapp.estado", "wa_mensajes", m.Id, new { e.Estado, e.Codigo }, 0);
        }
        await db.Flush();
        return m != null;
    }
}
