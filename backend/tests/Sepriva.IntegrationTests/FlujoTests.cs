using System.Net;
using System.Net.Http.Json;
using static Sepriva.IntegrationTests.Entorno;

namespace Sepriva.IntegrationTests;

public sealed class FlujoTests
{
    [Fact]
    public async Task CicloCompletoConPostgreSql()
    {
        await using var app = new Entorno();
        using var client = await app.Preparar();
        var hoy = DateOnly.Parse((await Get(client, "sesion")).GetProperty("hoy").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/codigos-postales/01A00")).StatusCode);
        await Personal(client, hoy);
        await Comunicacion.Verificar(app, client, hoy);
        await Seguridad(app, client);
        var eventos = await Get(client, "auditoria");
        Assert.True(eventos.GetProperty("total").GetInt32() >= 15);
        Assert.DoesNotContain("password", eventos.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/respaldos")).StatusCode);
        var logout = await client.PostAsync("/api/sesion/salir", null);
        logout.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/sesion")).StatusCode);
        using var anterior = app.CreateClient();
        anterior.DefaultRequestHeaders.Add("Cookie", app.CookieAnterior);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anterior.GetAsync("/api/sesion")).StatusCode);
    }

    private static async Task Personal(HttpClient client, DateOnly hoy)
    {
        const string domicilioAnterior = "Domicilio de prueba en texto libre";
        var alta = new { numeroEmpleado = "0001", datos = new { nombreCompleto = "Persona de prueba",
            domicilio = domicilioAnterior, rfc = "XÑXX000101ZZZ" },
            fechaIngreso = hoy.AddDays(-30) };
        var id = await Crear(client, "empleados", alta);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/empleados", alta)).StatusCode);
        var invalida = new
        {
            numeroEmpleado = "0002",
            datos = new { nombreCompleto = "Prueba fuera de fecha" },
            fechaIngreso = hoy.AddDays(1)
        };
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await client.PostAsJsonAsync("/api/empleados", invalida)).StatusCode);
        var otro = await Crear(client, "empleados", new { numeroEmpleado = "0002",
            datos = new { nombreCompleto = "Otra persona de prueba" }, alta.fechaIngreso });
        var edit = await client.PutAsJsonAsync($"/api/empleados/{id}", new
        {
            nombreCompleto = "Prueba actualizada", alta.datos.rfc
        });
        edit.EnsureSuccessStatusCode();
        var expediente = await Get(client, $"empleados/{id}");
        Assert.Equal("0001", expediente.GetProperty("numeroEmpleado").GetString());
        Assert.Equal("Prueba actualizada", expediente.GetProperty("datos").GetProperty("nombreCompleto").GetString());
        Assert.Equal(domicilioAnterior, expediente.GetProperty("datos").GetProperty("domicilio").GetString());
        Assert.Equal("XÑXX000101ZZZ", expediente.GetProperty("datos").GetProperty("rfc").GetString());
        await Crear(client, $"empleados/{id}/baja", new { fecha = hoy.AddDays(-10), motivo = "Prueba" });
        Assert.Empty((await Get(client, "catalogos/candidatos?nombre=0001")).EnumerateArray());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsJsonAsync(
            "/api/catalogos/supervisores", new { empleadoId = id })).StatusCode);
        Assert.False((await Get(client, $"empleados/{id}")).GetProperty("activo").GetBoolean());
        Assert.Equal(20, (await Get(client, $"empleados/{id}")).GetProperty("antiguedadDias").GetInt32());
        Assert.Equal("1 quincena y 5 días", (await Get(client, $"empleados/{id}")).GetProperty("antiguedad").GetString());
        await Crear(client, $"empleados/{id}/reingreso", new { fecha = hoy.AddDays(-4) });
        expediente = await Get(client, $"empleados/{id}");
        Assert.Equal(4, expediente.GetProperty("antiguedadDias").GetInt32());
        Assert.Equal("4 días", expediente.GetProperty("antiguedad").GetString());
        Assert.Equal(2, expediente.GetProperty("historial").GetArrayLength());
        Assert.Equal(id, expediente.GetProperty("id").GetInt64());
        await DescargarPdf(client, id);
        await Asistencias(client, hoy, id, otro);
        var dashboard = await Get(client, "reportes/inicio");
        Assert.Equal(2, dashboard.GetProperty("total").GetInt32());
        Assert.Equal(3, dashboard.GetProperty("asistencias").GetInt32());
        foreach (var tipo in new[] { "activos", "inactivos", "altas", "bajas", "antiguedad" })
            await Get(client, $"reportes/laboral?tipo={tipo}&desde={hoy.AddDays(-31):yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}");
    }

    private static async Task DescargarPdf(HttpClient client, long id)
    {
        using var respuesta = await client.GetAsync($"/api/empleados/{id}/pdf");
        respuesta.EnsureSuccessStatusCode();
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
        Assert.Equal("application/pdf", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Expediente_Empleado_0001.pdf", respuesta.Content.Headers.ContentDisposition?.FileNameStar);
        var bytes = await respuesta.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.AsSpan().StartsWith("%PDF-"u8));
        Assert.Contains("expediente.descargar", (await Get(client, "auditoria")).ToString());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/empleados/0/pdf")).StatusCode);
    }

    private static async Task Asistencias(HttpClient client, DateOnly hoy, long id, long otro)
    {
        foreach (var busqueda in new[] { "0002", "Otra persona de prueba" })
        {
            var candidato = Assert.Single((await Get(client, "catalogos/candidatos?nombre=" + busqueda)).EnumerateArray());
            Assert.Equal(otro, candidato.GetProperty("id").GetInt64());
        }
        var supervisorId = await Crear(client, "catalogos/supervisores", new { empleadoId = otro });
        Assert.Empty((await Get(client, "catalogos/candidatos?nombre=0002")).EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(
            "/api/catalogos/supervisores", new { empleadoId = otro })).StatusCode);
        var servicioId = await Crear(client, "catalogos/servicios", new { clave = "TEST", nombre = "Uno", tipo = "temporal" });
        var segundo = await Crear(client, "catalogos/servicios", new { clave = "TEST-B", nombre = "Dos" });
        var dto = new { fecha = hoy, empleadoId = id, servicioId, supervisorId, jornada = "diurna" };
        foreach (var activo in new[] { false, true })
        {
            var r = await client.PutAsJsonAsync($"/api/catalogos/servicios/{servicioId}", new { activo });
            r.EnsureSuccessStatusCode();
            if (!activo)
                Assert.Equal(HttpStatusCode.UnprocessableEntity,
                    (await client.PostAsJsonAsync("/api/asistencias", dto)).StatusCode);
        }

        var altas = await Task.WhenAll(client.PostAsJsonAsync("/api/asistencias", dto),
            client.PostAsJsonAsync("/api/asistencias", dto));
        var exito = Assert.Single(altas, r => r.IsSuccessStatusCode);
        Assert.Single(altas, r => r.StatusCode == HttpStatusCode.Conflict);
        var a = await exito.Content.ReadFromJsonAsync<long>();
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/asistencias", dto)).StatusCode);
        await Crear(client, "asistencias", dto with { empleadoId = otro });
        var nocturna = dto with { jornada = "nocturna" };
        await Crear(client, "asistencias", nocturna);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/asistencias", nocturna)).StatusCode);
        var diurnas = await Get(client,
            $"asistencias?desde={hoy:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}&servicioId={servicioId}&jornada=diurna");
        Assert.Equal(2, diurnas.GetProperty("total").GetInt32());
        var cambio = new { datos = dto with { servicioId = segundo }, motivo = "Servicio incorrecto" };
        (await client.PutAsJsonAsync($"/api/asistencias/{a}", cambio)).EnsureSuccessStatusCode();
        var lista = await Get(client, $"asistencias?desde={hoy:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}&empleadoId={id}&servicioId={segundo}");
        Assert.Equal(1, lista.GetProperty("total").GetInt32());
        var baja = await client.PostAsJsonAsync($"/api/empleados/{id}/baja", new { fecha = hoy.AddDays(-1) });
        Assert.Equal(HttpStatusCode.Conflict, baja.StatusCode);
        await Faltas.Verificar(client, hoy, id, supervisorId, servicioId, segundo);
    }

    private static async Task Seguridad(Entorno app, HttpClient client)
    {
        using var sinToken = app.CreateClient();
        sinToken.DefaultRequestHeaders.Add("Cookie", app.CookieAnterior);
        var rechazo = await sinToken.PostAsJsonAsync("/api/asistencias", new { estado = "falta" });
        Assert.Equal(HttpStatusCode.BadRequest, rechazo.StatusCode);
        var error = await rechazo.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Contains("Sesión de formulario", error.GetProperty("mensaje").GetString());

        using var consulta = app.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await consulta.GetAsync("/api/empleados/1/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await consulta.GetAsync("/api/asistencias/lista")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await consulta.GetAsync("/api/codigos-postales/01030")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await consulta.PostAsJsonAsync("/api/sesion/entrar", new { })).StatusCode);
        var rolId = await Crear(client, "roles", new { nombre = "Prueba limitada", permisos = new[] { "empleados.listar" } });
        var clave = Guid.NewGuid().ToString("N");
        var cuenta = new { nombreUsuario = "prueba.dos", correo = "test@example.invalid" };
        var usuario = await Crear(client, "usuarios", new { rolId, clave, cuenta, nombreCompleto = "Cuenta limitada" });
        await Entrar(consulta, cuenta.nombreUsuario, clave);
        Assert.Equal(HttpStatusCode.OK, (await consulta.GetAsync("/api/empleados?buscar=Prueba")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/api/empleados/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/api/empleados/1/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/api/codigos-postales/01030")).StatusCode);
        foreach (var ruta in new[] { "whatsapp/conversaciones", "whatsapp/avisos", "whatsapp/configuracion",
            "whatsapp/archivos/1", "asistencias/pdf", "whatsapp/tiempo-real" })
            Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/api/" + ruta)).StatusCode);
        await Faltas.VerificarPermisos(client, consulta, rolId);
        var quitar = await client.PutAsJsonAsync($"/api/roles/{rolId}",
            new { nombre = "Prueba limitada", permisos = Array.Empty<string>() });
        quitar.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync("/api/empleados")).StatusCode);
        var estado = await client.PutAsJsonAsync($"/api/usuarios/{usuario}/estado", new { activo = false });
        estado.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await consulta.GetAsync("/api/sesion")).StatusCode);
    }
}
