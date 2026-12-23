using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Sepriva.Api.Configuracion;

public static class Arranque
{
    // Los atributos de los records posicionales están en los parámetros del constructor.
    private static void Validar(object datos)
    {
        var tipo = datos.GetType();
        var contexto = new ValidationContext(datos);
        foreach (var parametro in tipo.GetConstructors().Single().GetParameters())
        {
            var valor = tipo.GetProperty(parametro.Name!)!.GetValue(datos);
            Validator.ValidateValue(valor, contexto, parametro.GetCustomAttributes<ValidationAttribute>());
        }
    }

    public static async Task Ejecutar(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        try
        {
            string Leer(string key) => config["Inicial:" + key] ?? "";
            var cuenta = new Cuenta(Leer("Usuario"), Leer("Correo"));
            var dto = new NuevaCuenta(cuenta, Leer("Nombre"), 1, Leer("Clave"));
            var rol = new DatosRol(Leer("Rol"), Leer("Permisos").Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            foreach (var item in new object[] { cuenta, dto, rol })
                Validar(item);
            await scope.ServiceProvider.GetRequiredService<Inicializador>().Crear(dto, rol);
            Console.WriteLine("Cuenta inicial creada.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex is ReglaException e ? e.Message :
                "No se pudo inicializar. Revisa la conexión y los datos de la cuenta.");
            Environment.ExitCode = 1;
        }
    }
}
