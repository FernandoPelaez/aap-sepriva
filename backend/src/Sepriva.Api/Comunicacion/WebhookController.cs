using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Sepriva.Application.WhatsApp;
using Sepriva.Infrastructure.WhatsApp;

namespace Sepriva.Api.Comunicacion;

// Únicamente esta acción usa la firma de Meta en lugar del token de formulario.
[AttributeUsage(AttributeTargets.Method)]
public sealed class FirmaMetaAttribute : Attribute;

[ApiController, AllowAnonymous, Route("api/whatsapp/webhook")]
public sealed class WebhookController(IOptions<OpcionesMeta> opciones, Recepcion servicio) : ControllerBase
{
    private readonly OpcionesMeta config = opciones.Value;

    [HttpGet]
    public IActionResult Verificar([FromQuery(Name = "hub.mode")] string? modo,
        [FromQuery(Name = "hub.verify_token")] string? token, [FromQuery(Name = "hub.challenge")] string? reto)
    {
        if (!config.Configurada) return StatusCode(503);
        if (modo != "subscribe" || string.IsNullOrEmpty(reto) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token ?? ""), Encoding.UTF8.GetBytes(config.Verificacion)))
            return StatusCode(403);
        return Content(reto, "text/plain");
    }

    [HttpPost, FirmaMeta, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Recibir(CancellationToken ct)
    {
        if (!config.Configurada) return StatusCode(503);
        var firma = Request.Headers["X-Hub-Signature-256"].ToString();
        if (firma.Length != 71 || !firma.StartsWith("sha256=", StringComparison.Ordinal)
            || !firma[7..].All(char.IsAsciiHexDigit)) return StatusCode(403);
        using var bytes = new MemoryStream();
        await Request.Body.CopyToAsync(bytes, ct);
        var contenido = bytes.ToArray();
        var calculada = HMACSHA256.HashData(Encoding.UTF8.GetBytes(config.Secreto), contenido);
        if (!CryptographicOperations.FixedTimeEquals(calculada, Convert.FromHexString(firma[7..]))) return StatusCode(403);
        Lote lote;
        try { lote = EventoMeta.Leer(contenido, config); }
        catch (JsonException) { return BadRequest(); }
        await servicio.Procesar(lote);
        return Ok();
    }
}
