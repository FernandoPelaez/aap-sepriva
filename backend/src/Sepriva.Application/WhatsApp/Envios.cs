using Sepriva.Application.Seguridad;

namespace Sepriva.Application.WhatsApp;

public sealed class Envios(IStore db, IActor actor, ICanal canal, IArchivosWa archivos, TimeProvider reloj,
    Auditoria audit, IActualizaciones cambios)
{
    public async Task<Confirmacion> Enviar(long id, Guid solicitud, string? texto, ArchivoLocal? pdf,
        string? plantilla, bool consentimiento, CancellationToken ct)
    {
        if (!canal.Configurado) throw new ReglaException("WhatsApp no está configurado.", 503);
        if (solicitud == Guid.Empty) throw new ReglaException("Falta el identificador de envío.");
        if (!actor.Allows(Accesos.Mensajes) || pdf != null && !actor.Allows(Accesos.Documentos))
            throw new ReglaException("No puedes enviar este contenido.", 403);
        var anterior = await db.First(db.Query<MensajeWa>().Where(m => m.Solicitud == solicitud));
        if (anterior != null)
        {
            if (anterior.UsuarioId != actor.Id || anterior.ConversacionId != id) throw ReglaException.NoExiste();
            return new(anterior.Id, anterior.Estado);
        }
        var destino = await db.First(from c in db.Query<ConversacionWa>()
            join t in db.Query<ContactoWa>() on c.ContactoId equals t.Id
            where c.Id == id && t.NumeroId == canal.NumeroId select new { c.UltimaEntrada, t.Telefono })
            ?? throw ReglaException.NoExiste();
        var cuerpo = texto?.Trim() ?? "";
        if (cuerpo.Length > (pdf == null ? 4096 : 1024) || cuerpo.Contains('\0'))
            throw new ReglaException("El texto es demasiado largo o contiene caracteres no válidos.");

        Plantilla? aprobada = null;
        if (!string.IsNullOrEmpty(plantilla))
        {
            if (!consentimiento || cuerpo.Length != 0) throw new ReglaException("Confirma el consentimiento y utiliza la plantilla sin modificar.");
            aprobada = await canal.Plantilla(pdf != null, ct);
            if (aprobada == null || aprobada.Nombre != plantilla)
                throw new ReglaException("No se pudo validar la plantilla aprobada.");
        }
        else
        {
            if (destino.UltimaEntrada.AddHours(24) <= reloj.GetUtcNow())
                throw new ReglaException("La ventana de 24 horas terminó. Se necesita una plantilla aprobada.");
            if (pdf == null && cuerpo.Length == 0) throw new ReglaException("Escribe un mensaje o adjunta un PDF.");
        }

        if (pdf != null) archivos.Validar(pdf, true);

        // Primero reservar el envío. Ninguna llamada a Meta mantiene una transacción abierta.
        var mensaje = new MensajeWa { ConversacionId = id, UsuarioId = actor.Id, Solicitud = solicitud,
            Tipo = pdf != null ? "document" : aprobada == null ? "text" : "template",
            Texto = aprobada?.Texto ?? (cuerpo.Length > 0 ? cuerpo : "Documento PDF"),
            Estado = "pendiente", Fecha = reloj.GetUtcNow(), ActualizadoEn = reloj.GetUtcNow() };
        await db.Transaction(async () =>
        {
            db.Add(mensaje);
            await db.Flush();
            audit.Anotar("whatsapp.reservar", "wa_mensajes", mensaje.Id, new { solicitud, plantilla, consentimiento });
            return mensaje.Id;
        });

        Resultado resultado;
        try
        {
            if (pdf != null)
            {
                var clave = await archivos.Guardar(pdf.Contenido, ct);
                db.Add(new ArchivoWa { MensajeId = mensaje.Id, Tipo = pdf.Tipo, Nombre = pdf.Nombre,
                    Clave = clave, Bytes = pdf.Contenido.Length });
                await db.Flush();
            }
            resultado = await canal.Enviar(new(destino.Telefono, solicitud, cuerpo, pdf, aprobada), ct);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException or OperationCanceledException or UnauthorizedAccessException)
        {
            resultado = new("incierto");
        }

        var respuesta = await db.TransaccionIdempotente(async () =>
        {
            var fila = (await db.First(db.Query<MensajeWa>().Where(m => m.Id == mensaje.Id)))!;
            fila.Externo ??= resultado.Externo;
            fila.Confirmar(resultado.Estado, reloj.GetUtcNow());
            if (fila.Externo != null)
            {
                var eventos = await db.List(db.Query<EventoWa>().Where(e => e.NumeroId == canal.NumeroId && e.Externo == fila.Externo));
                foreach (var e in eventos) fila.Confirmar(e.Estado, e.Fecha);
            }
            var chat = (await db.First(db.Query<ConversacionWa>().Where(c => c.Id == id)))!;
            if (chat.Actividad < fila.Fecha) chat.Actividad = fila.Fecha;
            audit.Anotar("whatsapp.enviar", "wa_mensajes", fila.Id, new { fila.Estado, fila.Tipo, solicitud });
            return new Confirmacion(fila.Id, fila.Estado);
        });
        await cambios.Avisar();
        return respuesta;
    }
}
