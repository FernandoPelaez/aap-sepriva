using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Sepriva.Application.Seguridad;

namespace Sepriva.Infrastructure.Seguridad;

public sealed class Claves : IClaves
{
    private readonly PasswordHasher<Usuario> hasher = new(Options.Create(
        new PasswordHasherOptions { IterationCount = 220_000 }));
    private readonly Usuario vacio = new();

    public Claves()
    {
        vacio.PasswordHash = hasher.HashPassword(vacio, Guid.NewGuid().ToString("N"));
    }

    public string Crear(Usuario usuario, string clave)
    {
        if (string.IsNullOrWhiteSpace(clave) || clave.Length is < 12 or > 128)
            throw new ReglaException("La contraseña debe tener entre 12 y 128 caracteres.");
        return hasher.HashPassword(usuario, clave);
    }

    public bool Verificar(Usuario? usuario, string clave)
    {
        var u = usuario ?? vacio;
        var result = hasher.VerifyHashedPassword(u, u.PasswordHash, clave);
        return usuario != null && result != PasswordVerificationResult.Failed;
    }
}
