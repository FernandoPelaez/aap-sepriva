using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Npgsql;
using Sepriva.Api.Configuracion;

namespace Sepriva.IntegrationTests;

public sealed class ErroresTests
{
    [Theory]
    [InlineData("28P01", 500, "No se completó la operación. Inténtalo de nuevo.")]
    [InlineData("23505", 409, "Registro repetido o periodos superpuestos.")]
    [InlineData("23514", 422, "Los datos incumplen una regla de integridad.")]
    public async Task SoloRegistraCodigoYSolicitudEnErroresDeServidor(string codigo, int estado, string mensaje)
    {
        var contexto = new DefaultHttpContext { TraceIdentifier = "solicitud-prueba" };
        using var cuerpo = new MemoryStream();
        contexto.Response.Body = cuerpo;
        var registro = new Registro();
        var causa = new PostgresException("texto privado", "ERROR", "ERROR", codigo, detail: "detalle privado");
        var middleware = new Errores(_ => throw new InvalidOperationException("envoltura", causa), registro);
        await middleware.InvokeAsync(contexto);

        Assert.Equal(estado, contexto.Response.StatusCode);
        cuerpo.Position = 0;
        var respuesta = await System.Text.Json.JsonSerializer.DeserializeAsync<Dictionary<string, string>>(cuerpo);
        Assert.Equal(mensaje, Assert.Single(respuesta!).Value);
        if (estado == 500)
            Assert.Equal("Error de PostgreSQL SQLSTATE 28P01 en solicitud solicitud-prueba", Assert.Single(registro.Lineas));
        else
            Assert.Empty(registro.Lineas);
    }

    private sealed class Registro : ILogger<Errores>
    {
        public List<string> Lineas { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Assert.Null(exception);
            Lineas.Add(formatter(state, exception));
        }
    }
}
