using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Sepriva.Application.WhatsApp;
using Sepriva.Infrastructure.WhatsApp;

namespace Sepriva.Api.Comunicacion;

[Requiere(Accesos.Conversaciones)]
public sealed class CentroWa : Hub
{
    public override Task OnConnectedAsync()
    {
        var http = Context.GetHttpContext()!;
        var origen = http.Request.Headers.Origin.ToString();
        var permitido = http.RequestServices.GetRequiredService<IConfiguration>()["Web:Origen"];
        if (string.IsNullOrWhiteSpace(origen) ||
            (origen != $"{http.Request.Scheme}://{http.Request.Host}" && origen != permitido))
            Context.Abort();
        return base.OnConnectedAsync();
    }
}

public sealed class TiempoReal(IHubContext<CentroWa> centro, ILogger<TiempoReal> logger) : IActualizaciones
{
    // Un aviso sin datos personales. Cada lectura REST vuelve a validar la sesión y el rol.
    public async Task Avisar()
    {
        try { await centro.Clients.All.SendAsync("Actualizar"); }
        catch (Exception ex) { logger.LogWarning("Aviso de actualización omitido ({Tipo}).", ex.GetType().Name); }
    }
}

public sealed class TrabajadorMedios(IServiceScopeFactory ambitos, IOptions<OpcionesMeta> opciones,
    ILogger<TrabajadorMedios> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!opciones.Value.Configurada) return;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var ambito = ambitos.CreateAsyncScope();
                var servicio = ambito.ServiceProvider.GetRequiredService<DescargaMedios>();
                if (await servicio.Siguiente(ct)) continue;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogWarning("Medios pendientes ({Tipo}).", ex.GetType().Name); }
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
        }
    }
}
