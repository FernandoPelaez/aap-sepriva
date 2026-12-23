using Npgsql;

namespace Sepriva.Api.Configuracion;

public sealed class Errores(RequestDelegate next, ILogger<Errores> logger)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
        {
            // El cliente canceló la solicitud.
        }
        catch (Exception ex) when (!ctx.Response.HasStarted)
        {
            var causa = ex.GetBaseException();
            var (code, message) = Traducir(causa);
            if (code >= 500)
            {
                Registrar(causa, ctx.TraceIdentifier);
            }

            ctx.Response.StatusCode = code;
            await ctx.Response.WriteAsJsonAsync(new { mensaje = message });
        }
    }

    private void Registrar(Exception causa, string solicitud)
    {
        // El mensaje y el detalle de PostgreSQL pueden contener datos del expediente.
        if (causa is PostgresException postgres)
        {
            logger.LogError("Error de PostgreSQL SQLSTATE {SqlState} en solicitud {Id}",
                postgres.SqlState, solicitud);
            return;
        }

        logger.LogError("Error {Tipo} en solicitud {Id}", causa.GetType().Name, solicitud);
    }

    private static (int, string) Traducir(Exception ex) => ex switch
    {
        ReglaException e => (e.Status, e.Message),
        BadHttpRequestException => (400, "Revisa los datos enviados."),
        PostgresException { SqlState: "23505" or "23P01" } => (409, "Registro repetido o periodos superpuestos."),
        PostgresException { SqlState: "40001" or "40P01" } => (409, "Hubo otro cambio. Actualiza y vuelve a intentarlo."),
        PostgresException { SqlState: "23514" or "23503" or "22001" } => (422, "Los datos incumplen una regla de integridad."),
        Amazon.Runtime.AmazonClientException or Amazon.Runtime.AmazonServiceException => (503, "AWS no pudo completar la operación."),
        _ => (500, "No se completó la operación. Inténtalo de nuevo.")
    };
}
