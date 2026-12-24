using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sepriva.Application.Asistencias;
using Sepriva.Application.Configuracion;
using Sepriva.Application.Personal;
using Sepriva.Application.Seguridad;
using Sepriva.Infrastructure.Aws;
using Sepriva.Infrastructure.Documentos;
using Sepriva.Infrastructure.Persistence;
using Sepriva.Infrastructure.Postal;
using Sepriva.Infrastructure.Seguridad;

namespace Sepriva.Infrastructure;

public static class Dependencias
{
    public static void AgregarPersistencia(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<SeprivaContext>(options => options
            .UseNpgsql(config.GetConnectionString("Sepriva") ??
                throw new InvalidOperationException("Configura ConnectionStrings__Sepriva.")));
        services.AddScoped<IStore>(p => p.GetRequiredService<SeprivaContext>());
        services.AddSingleton<IClaves, Claves>();
        services.AddScoped<IRespaldos, RespaldosAws>();
        services.AddScoped<IImagenes, ImagenesPrivadas>();
        services.AddSingleton<IExpedientePdf, ExpedientePdf>();
        services.AddSingleton<IListasPdf, ListasPdf>();

        var archivo = config["CodigosPostales:Archivo"];
        if (!string.IsNullOrWhiteSpace(archivo))
        {
            services.AddSingleton<ICatalogoPostal>(new CatalogoLocal(archivo));
        }
        else
        {
            services.AddHttpClient<ICatalogoPostal, Postali>(http =>
            {
                http.BaseAddress = new Uri("https://postali.app/api/v1/mx/cp/");
                http.Timeout = TimeSpan.FromSeconds(4);
                http.MaxResponseContentBufferSize = 512 * 1024;
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            });
        }
    }
}
