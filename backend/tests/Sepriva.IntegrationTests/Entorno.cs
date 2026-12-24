using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Sepriva.Application.WhatsApp;
using Sepriva.Infrastructure.WhatsApp;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sepriva.Application.Seguridad;

namespace Sepriva.IntegrationTests;

public sealed class Entorno : WebApplicationFactory<Program>
{
    private bool conBase;
    internal readonly MetaSimulado Meta = new();
    internal readonly string Secreto = Guid.NewGuid().ToString("N");
    private readonly string directorio = Path.Combine(Path.GetTempPath(), "sepriva-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string clave = Guid.NewGuid().ToString("N");
    public string CookieAnterior { get; private set; } = "";

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
        .UseEnvironment("Testing")
        .UseSetting("Respaldos:Maquina", "")
        .UseSetting("Respaldos:Region", "")
        .UseSetting("Respaldos:Bucket", "")
        .UseSetting("Archivos:Directorio", directorio)
        .ConfigureTestServices(servicios =>
        {
            servicios.PostConfigure<OpcionesMeta>(o =>
            {
                o.Secreto = o.Verificacion = o.Token = conBase ? Secreto : "";
                o.Version = "v23.0";
                o.NumeroId = "101";
                o.CuentaId = "102";
                o.Plantilla = "prueba";
                o.Idioma = "es";
            });
            servicios.AddHttpClient<ICanal, MetaCloud>().ConfigurePrimaryHttpMessageHandler(() => Meta);
        });

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(directorio)) Directory.Delete(directorio, recursive: true);
    }

    public async Task<HttpClient> Preparar()
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Sepriva") ?? "";
        var database = new NpgsqlConnectionStringBuilder(cs).Database;
        if (database?.EndsWith("_pruebas", StringComparison.Ordinal) != true)
            throw new InvalidOperationException("Usa una base vacía, con esquema instalado y sufijo _pruebas.");

        conBase = true;
        using var scope = Services.CreateScope();
        var inicial = scope.ServiceProvider.GetRequiredService<Inicializador>();
        var cuenta = new NuevaCuenta(new Cuenta("test.root", "root@example.invalid"), "Pruebas", 1, clave);
        await inicial.Crear(cuenta, new DatosRol("Prueba integral", Accesos.Catalogo.Keys.ToArray()));
        var client = CreateClient();
        CookieAnterior = await Entrar(client, "test.root", clave);
        return client;
    }

    public static async Task<string> Entrar(HttpClient client, string nombreUsuario, string clave)
    {
        await Csrf(client);
        var result = await client.PostAsJsonAsync("/api/sesion/entrar", new { nombreUsuario, clave });
        result.EnsureSuccessStatusCode();
        await Csrf(client);
        return result.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("Sepriva.Sesion=")).Split(';')[0];
    }

    private static async Task Csrf(HttpClient client)
    {
        var respuesta = await client.GetAsync("/api/sesion/csrf");
        var token = respuesta.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("XSRF-TOKEN="));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token.Split(';')[0].Split('=', 2)[1]);
    }

    public static async Task<long> Crear(HttpClient client, string path, object dto)
    {
        var r = await client.PostAsJsonAsync("/api/" + path, dto);
        Assert.True(r.IsSuccessStatusCode, path + " " + (int)r.StatusCode + " " + await r.Content.ReadAsStringAsync());
        return await r.Content.ReadFromJsonAsync<long>();
    }

    public static async Task<JsonElement> Get(HttpClient client, string path) =>
        await client.GetFromJsonAsync<JsonElement>("/api/" + path);
}
