using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Sepriva.Api.Seguridad;

public sealed class Actor(IHttpContextAccessor accessor) : IActor
{
    private ClaimsPrincipal? Actual => accessor.HttpContext?.User;
    public long Id => long.TryParse(Actual?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public bool Allows(string permission) => Actual?.HasClaim("permiso", permission) == true;
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequiereAttribute(params string[] opciones) : AuthorizeAttribute,
    IAuthorizationRequirement, IAuthorizationRequirementData
{
    public string[] Opciones { get; } = opciones;
    public IEnumerable<IAuthorizationRequirement> GetRequirements() { yield return this; }
}

public sealed class Permisos : AuthorizationHandler<RequiereAttribute>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, RequiereAttribute requirement)
    {
        if (requirement.Opciones.Any(p => context.User.HasClaim("permiso", p)))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
