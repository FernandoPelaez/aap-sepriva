using Sepriva.Api.Configuracion;
using Sepriva.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarPersistencia(builder.Configuration);
builder.Services.AgregarModulos();
builder.Services.AgregarSeguridad(builder.Environment, builder.Configuration);

var app = builder.Build();
if (args.Contains("permisos"))
{
    foreach (var permiso in Accesos.Catalogo)
        Console.WriteLine($"{permiso.Key}  {permiso.Value}");
    return;
}

if (args.Contains("inicializar"))
{
    await Arranque.Ejecutar(app.Services, builder.Configuration);
    return;
}

app.UsarApi();
app.Run();

public partial class Program;
