using System.Text.Json;
using System.Text.Json.Serialization;
using Sepriva.Application.Asistencias;
using Sepriva.Application.Configuracion;
using Sepriva.Application.Personal;
using Sepriva.Application.Reportes;

namespace Sepriva.Api.Configuracion;

public static class Modulos
{
    public static void AgregarModulos(this IServiceCollection services)
    {
        services.AddControllers().AddJsonOptions(o =>
        {
            o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false));
            o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        }).ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = _ =>
            new BadRequestObjectResult(new { mensaje = "Revisa los campos obligatorios, los formatos y las fechas." }));
        services.AddOpenApi();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<Reloj>();
        services.AddScoped<Auditoria>();
        services.AddScoped<PersonalService>();
        services.AddScoped<DescargaExpediente>();
        services.AddScoped<CodigosPostales>();
        services.AddScoped<AsistenciasService>();
        services.AddScoped<ConsultaAsistencias>();
        services.AddScoped<DescargaListas>();
        services.AddScoped<ReportesService>();
        services.AddScoped<EmpresaService>();
        services.AddScoped<ImagenesService>();
        services.AddScoped<CatalogosService>();
        services.AddScoped<RespaldosService>();
        services.AddScoped<SesionService>();
        services.AddScoped<UsuariosService>();
        services.AddScoped<RolesService>();
        services.AddScoped<Inicializador>();
    }

    public static void UsarApi(this WebApplication app)
    {
        app.UseMiddleware<Errores>();
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers.CacheControl = "no-cache, no-store";
            ctx.Response.Headers.Pragma = "no-cache";
            ctx.Response.Headers.XContentTypeOptions = "nosniff";
            ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
            ctx.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
            await next();
        });
        if (app.Environment.IsProduction())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseRouting();
        app.UseCors();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<ProteccionCsrf>();
        if (!app.Environment.IsProduction()) app.MapOpenApi().RequireAuthorization();
        app.MapControllers();
    }
}
