using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace Sepriva.Api.Controllers.Seguridad;

[ApiController, Route("api/sesion")]
public sealed class SesionController(SesionService service, IAntiforgery antiforgery, IHostEnvironment env) : ControllerBase
{
    [HttpGet("csrf"), AllowAnonymous]
    public IActionResult Csrf()
    {
        var token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken!;
        Response.Cookies.Append("XSRF-TOKEN", token, new CookieOptions
        {
            Secure = env.IsProduction() || Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/"
        });
        return NoContent();
    }

    [HttpPost("entrar"), AllowAnonymous, EnableRateLimiting("acceso")]
    public async Task<ActionResult<Perfil>> Entrar(Credenciales dto)
    {
        var sesion = await service.Entrar(dto);
        if (sesion == null) return Unauthorized(new { mensaje = "Usuario o contraseña incorrectos." });
        await HttpContext.SignInAsync(SeguridadWeb.Scheme, SeguridadWeb.Principal(sesion));
        return sesion.Perfil;
    }

    [HttpGet]
    public Perfil Actual() => (Perfil)HttpContext.Items[typeof(Perfil)]!;

    [HttpPost("salir")]
    public async Task<IActionResult> Salir()
    {
        try { await service.Salir(); }
        finally { await HttpContext.SignOutAsync(SeguridadWeb.Scheme); }
        return NoContent();
    }

    [HttpPut("cuenta")]
    public async Task<IActionResult> Cuenta(Cuenta dto)
    {
        await service.Editar(dto);
        await HttpContext.SignOutAsync(SeguridadWeb.Scheme);
        return NoContent();
    }

    [HttpPut("clave"), EnableRateLimiting("acceso")]
    public async Task<IActionResult> Clave(CambioClave dto)
    {
        await service.Cambiar(dto);
        await HttpContext.SignOutAsync(SeguridadWeb.Scheme);
        return NoContent();
    }
}
