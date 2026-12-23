using Sepriva.Application.Common;
using Sepriva.Domain.Enums;
using Sepriva.Domain.Rules;

namespace Sepriva.UnitTests;

public class ReglasTests
{
    private static readonly DateOnly Hoy = new(2026, 1, 30);

    [Fact]
    public void ReingresoConservaEmpleadoYRespetaUltimoDia()
    {
        var inicial = HistorialLaboral.Abrir(7, Hoy.AddDays(-20), Hoy, null);
        Assert.Throws<ReglaException>(() => HistorialLaboral.Abrir(7, Hoy, Hoy, inicial));
        HistorialLaboral.Cerrar(inicial, Hoy.AddDays(-5), Hoy, "Fin");
        Assert.Throws<ReglaException>(() => HistorialLaboral.Abrir(7, Hoy.AddDays(-5), Hoy, inicial));
        var siguiente = HistorialLaboral.Abrir(7, Hoy, Hoy, inicial);
        Assert.Equal(inicial.EmpleadoId, siguiente.EmpleadoId);
        Assert.Equal(TipoIngreso.Reingreso, siguiente.TipoIngreso);
        Assert.Null(siguiente.FechaBaja);
    }

    [Fact]
    public void FechasInvalidasNoAlteranPeriodo()
    {
        var periodo = HistorialLaboral.Abrir(1, Hoy, Hoy, null);
        Assert.Throws<ReglaException>(() => HistorialLaboral.Cerrar(periodo, Hoy.AddDays(-1), Hoy, null));
        Assert.Throws<ReglaException>(() => HistorialLaboral.Abrir(1, Hoy.AddDays(1), Hoy, null));
        Assert.Null(periodo.FechaBaja);
    }

    [Theory]
    [InlineData("00-00-00-0000-0", "NSS", "00000000000")]
    [InlineData("test-000101-zzz", "RFC", "TEST000101ZZZ")]
    [InlineData("xñxx-000101-zzz", "RFC", "XÑXX000101ZZZ")]
    [InlineData(null, "CURP", null)]
    public void NormalizarSinConvertirANumero(string? valor, string tipo, string? esperado) =>
        Assert.Equal(esperado, Texto.Identificador(valor, tipo));

    [Fact]
    public void RechazaIdentificadoresIncompletos() =>
        Assert.Throws<ReglaException>(() => Texto.Identificador("123", "NSS"));
}
