using Microsoft.AspNetCore.Antiforgery;

namespace Sepriva.Api.Seguridad;

public sealed class ProteccionCsrf(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery csrf)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<Sepriva.Api.Comunicacion.FirmaMetaAttribute>() == null &&
            context.Request.Method is "POST" or "PUT" or "PATCH" or "DELETE" &&
            !await csrf.IsRequestValidAsync(context))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { mensaje = "Sesión de formulario vencida. Actualiza la página." });
            return;
        }
        await next(context);
    }
}
