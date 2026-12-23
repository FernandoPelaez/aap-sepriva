using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sepriva.Application.Configuracion;
using Sepriva.Application.Seguridad;
using Sepriva.Infrastructure.Aws;
using Sepriva.Infrastructure.Persistence;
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
    }
}
