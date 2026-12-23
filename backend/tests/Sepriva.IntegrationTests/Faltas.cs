using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Sepriva.IntegrationTests.Entorno;

namespace Sepriva.IntegrationTests;

internal static class Faltas
{
    public static async Task Verificar(HttpClient cliente, DateOnly hoy, long empleadoId, long supervisorId,
        long servicioId, long segundo)
    {
        const string ruta = "/api/asistencias";
        var falta = new { fecha = hoy, empleadoId, supervisorId, servicioId, jornada = "diurna", estado = "falta" };
        foreach (var datos in new[] { falta with { fecha = hoy.AddDays(1) }, falta with { fecha = hoy.AddDays(-7) },
            falta with { empleadoId = long.MaxValue }, falta with { supervisorId = long.MaxValue },
            falta with { servicioId = long.MaxValue } })
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.PostAsJsonAsync(ruta, datos)).StatusCode);

        Assert.Empty((await Get(cliente, $"asistencias/personas?nombre=0001&fecha={hoy.AddDays(-7):yyyy-MM-dd}")).EnumerateArray());
        foreach (var datos in new[] { falta with { estado = "retardo" }, falta with { jornada = "mixta" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(ruta, datos)).StatusCode);

        foreach (var activo in new[] { false, true })
        {
            (await cliente.PutAsJsonAsync($"/api/catalogos/supervisores/{supervisorId}", new { activo })).EnsureSuccessStatusCode();
            if (!activo)
                Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.PostAsJsonAsync(ruta, falta)).StatusCode);
        }

        // Compiten dos estados para la misma clave. Solo puede persistir uno.
        var asistencia = falta with { estado = "asistencia" };
        var altas = await Task.WhenAll(cliente.PostAsJsonAsync(ruta, falta), cliente.PostAsJsonAsync(ruta, asistencia));
        var ganador = Assert.Single(altas, r => r.IsSuccessStatusCode);
        Assert.Single(altas, r => r.StatusCode == HttpStatusCode.Conflict);
        var id = await ganador.Content.ReadFromJsonAsync<long>();
        var cambio = new { datos = falta, motivo = "Estado incorrecto" };
        var invalido = cambio with { motivo = "Sin justificar" };
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.PutAsJsonAsync($"{ruta}/{id}", invalido)).StatusCode);
        (await cliente.PutAsJsonAsync($"{ruta}/{id}", cambio with { datos = asistencia })).EnsureSuccessStatusCode();
        (await cliente.PutAsJsonAsync($"{ruta}/{id}", cambio)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, asistencia)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, falta)).StatusCode);
        await Crear(cliente, "asistencias", falta with { servicioId = segundo, jornada = "nocturna" });
        await Crear(cliente, "asistencias", falta with { fecha = hoy.AddDays(-20) });

        var lista = $"asistencias/lista?fecha={hoy:yyyy-MM-dd}&supervisorId={supervisorId}&jornada=";
        var dia = (await Get(cliente, lista + "diurna")).EnumerateArray().ToList();
        Assert.Equal(3, dia.Count);
        Assert.Equal(2, dia.Select(r => r.GetProperty("servicioId").GetInt64()).Distinct().Count());
        Assert.All(dia, r => Assert.Equal("diurna", r.GetProperty("jornada").GetString()));
        Assert.Single(dia, r => r.GetProperty("estado").GetString() == "falta");
        var noche = (await Get(cliente, lista + "nocturna")).EnumerateArray().ToList();
        Assert.Equal(2, noche.Count);
        Assert.All(noche, r => Assert.Equal("nocturna", r.GetProperty("jornada").GetString()));

        var consulta = $"asistencias?desde={hoy:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}";
        Assert.Equal(3, (await Get(cliente, consulta)).GetProperty("total").GetInt32());
        Assert.Equal(2, (await Get(cliente, consulta + "&estado=falta")).GetProperty("total").GetInt32());
        foreach (var buscar in new[] { "0001", "Prueba actualizada" })
        {
            var filtro = $"&estado=falta&jornada=diurna&servicioId={servicioId}&supervisorId={supervisorId}&buscar={buscar}";
            var fila = Assert.Single((await Get(cliente, consulta + filtro)).GetProperty("items").EnumerateArray());
            Assert.Equal(id, fila.GetProperty("id").GetInt64());
        }

        var historial = await Get(cliente, $"asistencias/faltas/empleado/{empleadoId}");
        Assert.Equal(3, historial.GetProperty("total").GetInt32());
        Assert.All(historial.GetProperty("items").EnumerateArray(), fila =>
        {
            Assert.Equal(empleadoId, fila.GetProperty("empleadoId").GetInt64());
            Assert.Equal("falta", fila.GetProperty("estado").GetString());
        });
        var eventos = (await Get(cliente, "auditoria")).GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(eventos, e => e.GetProperty("accion").GetString() == "falta.registrar");
        var cambioFinal = eventos.First(e => e.GetProperty("accion").GetString() == "asistencia.corregir");
        using var detalle = JsonDocument.Parse(cambioFinal.GetProperty("detalle").GetString()!);
        Assert.Equal("Asistencia", detalle.RootElement.GetProperty("anterior").GetProperty("estado").GetString());
        Assert.Equal("Falta", detalle.RootElement.GetProperty("actual").GetProperty("estado").GetString());
        Assert.DoesNotContain("Prueba actualizada", detalle.RootElement.ToString());
    }

    public static async Task VerificarPermisos(HttpClient admin, HttpClient limitado, long rolId)
    {
        const string consulta = "/api/asistencias?desde=2020-01-01&hasta=2020-01-01";
        const string historial = "/api/asistencias/faltas/empleado/1";
        foreach (var ruta in new[] { "/api/asistencias/lista", "/api/catalogos/candidatos", historial })
            Assert.Equal(HttpStatusCode.Forbidden, (await limitado.GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await limitado.PostAsJsonAsync("/api/asistencias", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await limitado.PutAsJsonAsync("/api/asistencias/1", new { })).StatusCode);

        foreach (var permiso in new[] { "reportes.consultar", "expedientes.consultar", "asistencias.consultar" })
        {
            var rol = new { nombre = "Prueba limitada", permisos = new[] { permiso } };
            (await admin.PutAsJsonAsync($"/api/roles/{rolId}", rol)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Forbidden, (await limitado.GetAsync(historial)).StatusCode);
            if (permiso == "reportes.consultar")
            {
                Assert.Equal(HttpStatusCode.OK, (await limitado.GetAsync(consulta)).StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, (await limitado.GetAsync(consulta + "&estado=falta")).StatusCode);
            }
        }
    }
}
