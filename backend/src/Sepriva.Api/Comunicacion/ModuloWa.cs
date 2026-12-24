using Sepriva.Application.WhatsApp;
using Sepriva.Infrastructure.WhatsApp;

namespace Sepriva.Api.Comunicacion;

public static class ModuloWa
{
    public static void AgregarWhatsApp(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.Configure<OpcionesMeta>(configuracion.GetSection("WhatsApp"));
        servicios.AddHttpClient<ICanal, MetaCloud>(http =>
        {
            http.Timeout = TimeSpan.FromSeconds(90);
            http.MaxResponseContentBufferSize = 2 * 1024 * 1024;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
          .RemoveAllLoggers();
        servicios.AddScoped<ConsultasWa>();
        servicios.AddScoped<Envios>();
        servicios.AddScoped<Recepcion>();
        servicios.AddScoped<DescargaMedios>();
        servicios.AddSingleton<IArchivosWa, ArchivosPrivados>();
        servicios.AddSignalR();
        servicios.AddSingleton<IActualizaciones, TiempoReal>();
        servicios.AddHostedService<TrabajadorMedios>();
    }
}
