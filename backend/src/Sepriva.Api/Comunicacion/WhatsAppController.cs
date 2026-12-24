using Sepriva.Application.WhatsApp;
using Sepriva.Infrastructure.WhatsApp;

namespace Sepriva.Api.Comunicacion;

[ApiController, Route("api/whatsapp"), Requiere(Accesos.Conversaciones)]
public sealed class WhatsAppController(ConsultasWa consultas, Envios envios, ICanal canal) : ControllerBase
{
    [HttpGet("conversaciones")]
    public async Task<object> Listar(string? buscar, long? id, int pagina = 1) =>
        new { canal.Configurado, datos = await consultas.Conversaciones(buscar, pagina, id) };

    [HttpGet("conversaciones/{id:long}")]
    public Task<Page<Mensaje>> Mensajes(long id, int pagina = 1) => consultas.Historial(id, pagina);

    [HttpPost("conversaciones/{id:long}/leer")]
    public async Task<IActionResult> Leer(long id, long hasta)
    {
        await consultas.LeerChat(id, hasta);
        return NoContent();
    }

    [HttpGet("plantilla"), Requiere(Accesos.Mensajes)]
    public async Task<object> Plantilla(bool documento, CancellationToken ct) =>
        new { plantilla = await canal.Plantilla(documento, ct) };

    [HttpPost("conversaciones/{id:long}/enviar"), Requiere(Accesos.Mensajes)]
    [RequestSizeLimit(ArchivosPrivados.MaxPdf + 65536)]
    public async Task<Confirmacion> Enviar(long id, [FromForm] Formulario envio, CancellationToken ct)
    {
        ArchivoLocal? archivo = null;
        if (envio.Pdf is { } pdf)
        {
            if (!User.HasClaim("permiso", Accesos.Documentos)) throw new ReglaException("Sin permiso para enviar PDF.", 403);
            if (pdf.Length is <= 0 or > ArchivosPrivados.MaxPdf || Request.Form.Files.Count != 1)
                throw new ReglaException("Adjunta un solo PDF de hasta 100 MB.");
            using var contenido = new MemoryStream();
            await pdf.CopyToAsync(contenido, ct);
            archivo = new(EventoMeta.NombreSeguro(pdf.FileName, "Documento"), pdf.ContentType, contenido.ToArray());
        }
        return await envios.Enviar(id, envio.Solicitud, envio.Texto, archivo, envio.Plantilla, envio.Consentimiento, ct);
    }

    [HttpGet("archivos/{id:long}"), Requiere(Accesos.Archivos)]
    public async Task<IActionResult> Descargar(long id)
    {
        var a = await consultas.Archivo(id);
        return File(a.Contenido, a.Tipo, ArchivosPrivados.NombreDescarga(a.Nombre, a.Tipo), enableRangeProcessing: true);
    }

    [HttpGet("avisos"), Requiere(Accesos.Notificaciones)]
    public Task<Bandeja> Bandeja(int pagina = 1) => consultas.Avisos(pagina);

    [HttpPost("avisos/leer"), Requiere(Accesos.Notificaciones)]
    public async Task<IActionResult> Marcar(long? id)
    {
        await consultas.LeerAvisos(id);
        return NoContent();
    }
}

public sealed class Formulario
{
    public Guid Solicitud { get; set; }
    public string? Texto { get; set; }
    public IFormFile? Pdf { get; set; }
    public string? Plantilla { get; set; }
    public bool Consentimiento { get; set; }
}

[ApiController, Route("api/whatsapp/configuracion"), Requiere(Accesos.ConfigurarWhatsApp)]
public sealed class ConfiguracionWaController(ICanal canal, Auditoria audit, IStore db) : ControllerBase
{
    [HttpGet]
    public async Task<Integracion> Estado(CancellationToken ct)
    {
        var estado = await canal.Verificar(ct);
        audit.Anotar("whatsapp.verificar", "empresa", 1, new { estado.Disponible });
        await db.Flush();
        return estado;
    }
}
