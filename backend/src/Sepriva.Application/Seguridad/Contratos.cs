namespace Sepriva.Application.Seguridad;

public record Credenciales([Required, MaxLength(50)] string NombreUsuario, [Required, MaxLength(128)] string Clave);
public record CambioClave([Required, MaxLength(128)] string Actual, [Required, MinLength(12), MaxLength(128)] string Nueva);
public record Cuenta([Required, RegularExpression(@"^[a-zA-Z0-9_.-]{3,50}$")] string NombreUsuario,
    [Required, EmailAddress, MaxLength(254)] string Correo);
public record NuevaCuenta([Required] Cuenta Cuenta, [Required, MaxLength(200)] string NombreCompleto,
    [Range(1, long.MaxValue)] long RolId, [Required, MinLength(12), MaxLength(128)] string Clave);
public record DatosRol([Required, MaxLength(50)] string Nombre, [Required] string[] Permisos);
public record RolDto(long Id, string Nombre, string[] Permisos);
public record UsuarioDto(long Id, string NombreCompleto, string NombreUsuario, string Correo, long RolId, bool Activo);
public record Perfil(long Id, string NombreCompleto, string NombreUsuario, string Correo, string Rol,
    string[] Permisos, DateOnly Hoy);
public record Identidad(Perfil Perfil, long Version);
public record Asignacion([Range(1, long.MaxValue)] long RolId);

public interface IClaves
{
    string Crear(Usuario usuario, string clave);
    bool Verificar(Usuario? usuario, string clave);
}
