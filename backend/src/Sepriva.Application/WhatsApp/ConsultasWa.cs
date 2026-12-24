namespace Sepriva.Application.WhatsApp;

public sealed class ConsultasWa(IStore db, IActor actor, ICanal canal, IArchivosWa archivos, Auditoria audit, TimeProvider reloj)
{
    private IQueryable<ContactoWa> Contactos => db.Query<ContactoWa>().Where(t => t.NumeroId == canal.NumeroId);
    private IQueryable<LecturaWa> Lecturas => db.Query<LecturaWa>().Where(l => l.UsuarioId == actor.Id);
    private IQueryable<ConversacionWa> Chats => db.Query<ConversacionWa>().Where(c => Contactos.Any(t => t.Id == c.ContactoId));

    public Task<Page<Chat>> Conversaciones(string? buscar, int pagina, long? id)
    {
        var texto = Texto.Buscar(buscar);
        var mensajes = db.Query<MensajeWa>();
        var lecturas = Lecturas;
        var filas = from c in db.Query<ConversacionWa>()
                    join t in Contactos on c.ContactoId equals t.Id
                    where (!id.HasValue || id == c.Id) && (texto == "" || t.Telefono.Contains(texto)
                        || (t.Nombre != null && t.Nombre.ToLower().Contains(texto)))
                    orderby c.Actividad descending, c.Id descending
                    select new Chat(c.Id, t.Nombre, t.Telefono, c.Actividad, c.UltimaEntrada.AddHours(24),
                        mensajes.Where(m => m.ConversacionId == c.Id).OrderByDescending(m => m.Fecha)
                            .ThenByDescending(m => m.Id).Select(m => m.Texto.Substring(0, 100)).FirstOrDefault(),
                        lecturas.Count(l => l.MensajeLeido == null && mensajes.Any(m =>
                            m.Id == l.MensajeId && m.ConversacionId == c.Id)));
        return db.Page((IOrderedQueryable<Chat>)filas, pagina);
    }

    public async Task<Page<Mensaje>> Historial(long id, int pagina)
    {
        if (!await db.Any(Chats.Where(c => c.Id == id))) throw ReglaException.NoExiste();
        var mensajes = db.Query<MensajeWa>();
        var filas = from m in mensajes
                    join a in db.Query<ArchivoWa>() on m.Id equals a.MensajeId into adjuntos
                    from a in adjuntos.DefaultIfEmpty()
                    where m.ConversacionId == id
                    orderby m.Fecha descending, m.Id descending
                    select new Mensaje(m.Id, m.Tipo, m.Texto, m.Estado, m.Fecha,
                        m.Referencia == null ? null : mensajes.Where(r => r.Externo == m.Referencia && r.ConversacionId == id)
                            .Select(r => r.Texto.Substring(0, 160)).FirstOrDefault() ?? "Mensaje anterior",
                        a == null ? null : new Medio(a.Id, a.Nombre, a.Tipo, a.Clave != null, a.Proximo != null));
        return await db.Page((IOrderedQueryable<Mensaje>)filas, pagina, 50);
    }

    public async Task<(Stream Contenido, string Tipo, string Nombre)> Archivo(long id)
    {
        var a = await db.First(from archivo in db.Query<ArchivoWa>()
            join m in db.Query<MensajeWa>() on archivo.MensajeId equals m.Id
            join chat in Chats on m.ConversacionId equals chat.Id
            where archivo.Id == id select archivo);
        if (a?.Clave is not Guid clave) throw new ReglaException("El archivo no está disponible.", 404);
        var flujo = archivos.Abrir(clave);
        audit.Anotar("whatsapp.archivo", "wa_archivos", id);
        try { await db.Flush(); }
        catch { await flujo.DisposeAsync(); throw; }
        return (flujo, a.Tipo, a.Nombre);
    }

    private IQueryable<LecturaWa> Entregas =>
        from l in Lecturas join m in db.Query<MensajeWa>() on l.MensajeId equals m.Id
        join c in Chats on m.ConversacionId equals c.Id select l;

    public async Task<Bandeja> Avisos(int pagina)
    {
        var filas = from l in Lecturas
                    join m in db.Query<MensajeWa>() on l.MensajeId equals m.Id
                    join c in db.Query<ConversacionWa>() on m.ConversacionId equals c.Id
                    join t in Contactos on c.ContactoId equals t.Id
                    where l.Aviso
                    orderby l.Id descending
                    select new Aviso(l.Id, c.Id, t.Nombre ?? t.Telefono, m.Texto.Substring(0, 100), m.Fecha, l.AvisoLeido != null);
        return new(await db.Count(Entregas.Where(l => l.Aviso && l.AvisoLeido == null)),
            await db.Page((IOrderedQueryable<Aviso>)filas, pagina, 12));
    }

    public async Task LeerAvisos(long? id)
    {
        var filas = await db.List(Entregas.Where(l => l.Aviso && l.AvisoLeido == null && (id == null || l.Id == id)));
        foreach (var fila in filas) fila.AvisoLeido = reloj.GetUtcNow();
        await db.Flush();
    }

    public async Task LeerChat(long id, long hasta)
    {
        var filas = await db.List(from l in Lecturas join m in db.Query<MensajeWa>() on l.MensajeId equals m.Id
            join c in Chats on m.ConversacionId equals c.Id
            where c.Id == id && l.MensajeLeido == null && m.Id <= hasta select l);
        foreach (var fila in filas) fila.MensajeLeido = reloj.GetUtcNow();
        await db.Flush();
    }
}
