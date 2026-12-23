using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace Sepriva.Api.Seguridad;

public static class SeguridadWeb
{
    public const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;

    public static void AgregarSeguridad(this IServiceCollection services, IHostEnvironment env, IConfiguration config)
    {
        var secure = env.IsProduction() ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        services.AddHttpContextAccessor();
        services.AddScoped<IActor, Actor>();
        services.AddSingleton<IAuthorizationHandler, Permisos>();
        services.AddMemoryCache();
        services.AddSingleton<Tickets>();
        services.AddAuthentication(Scheme).AddCookie(o =>
        {
            o.Cookie.Name = "Sepriva.Sesion";
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = secure;
            o.ExpireTimeSpan = TimeSpan.FromHours(4);
            o.SlidingExpiration = false;
            o.Events.OnValidatePrincipal = Validar;
            o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
            o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
        });
        services.AddOptions<CookieAuthenticationOptions>(Scheme).Configure<Tickets>((o, store) => o.SessionStore = store);
        services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.AddAntiforgery(o =>
        {
            o.Cookie.Name = "Sepriva.Csrf";
            o.Cookie.SecurePolicy = secure;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.HeaderName = "X-XSRF-TOKEN";
        });
        services.AddCors(o => o.AddDefaultPolicy(policy =>
        {
            var origin = config["Web:Origen"];
            if (Uri.TryCreate(origin, UriKind.Absolute, out var uri) && (uri.Scheme == "https" || (!env.IsProduction() && uri.IsLoopback)))
                policy.WithOrigins(uri.GetLeftPart(UriPartial.Authority)).WithMethods("GET", "POST", "PUT")
                    .WithHeaders("Content-Type", "X-XSRF-TOKEN").AllowCredentials();
        }));
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = 429;
            o.AddPolicy("acceso", c => RateLimitPartition.GetFixedWindowLimiter(
                c.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
                }));
        });
    }

    private static async Task Validar(CookieValidatePrincipalContext ctx)
    {
        if (long.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
            long.TryParse(ctx.Principal?.FindFirstValue("version"), out var version))
        {
            var sesion = ctx.HttpContext.RequestServices.GetRequiredService<SesionService>();
            var perfil = await sesion.Validar(id, version);
            if (perfil != null)
            {
                ctx.HttpContext.Items[typeof(Perfil)] = perfil;
                ctx.ReplacePrincipal(Principal(new Identidad(perfil, version)));
                return;
            }
        }
        ctx.RejectPrincipal();
    }

    public static ClaimsPrincipal Principal(Identidad sesion)
    {
        var identity = new ClaimsIdentity(Scheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, sesion.Perfil.Id.ToString()));
        identity.AddClaim(new Claim("version", sesion.Version.ToString()));
        foreach (var permiso in sesion.Perfil.Permisos) identity.AddClaim(new Claim("permiso", permiso));
        return new ClaimsPrincipal(identity);
    }
}
