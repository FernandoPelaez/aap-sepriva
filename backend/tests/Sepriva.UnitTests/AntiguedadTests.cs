using System.Globalization;
using Sepriva.Application.Personal;

namespace Sepriva.UnitTests;

public class AntiguedadTests
{
    [Theory]
    [InlineData("2024-01-01", "2024-01-01", "0 días")]
    [InlineData("2024-02-28", "2024-02-29", "1 día")]
    [InlineData("2024-01-01", "2024-01-06", "5 días")]
    [InlineData("2024-01-01", "2024-01-08", "1 semana")]
    [InlineData("2024-01-01", "2024-01-15", "2 semanas")]
    [InlineData("2024-01-01", "2024-01-16", "1 quincena")]
    [InlineData("2024-01-01", "2024-01-23", "1 quincena y 1 semana")]
    [InlineData("2024-01-01", "2024-01-24", "1 quincena, 1 semana y 1 día")]
    [InlineData("2024-01-31", "2024-02-29", "1 mes")]
    [InlineData("2024-01-31", "2024-03-30", "1 mes y 30 días")]
    [InlineData("2024-01-31", "2024-04-30", "3 meses")]
    [InlineData("2024-02-29", "2025-02-28", "1 año")]
    [InlineData("2024-02-29", "2025-06-29", "1 año y 4 meses")]
    [InlineData("2019-12-21", "2025-03-03", "5 años, 2 meses y 10 días")]
    public void UsaAniversariosDelCalendario(string desde, string hasta, string esperado)
    {
        var ingreso = DateOnly.ParseExact(desde, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fin = DateOnly.ParseExact(hasta, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var dias = fin.DayNumber - ingreso.DayNumber;

        Assert.Equal(esperado, AntiguedadLaboral.Describir(ingreso, dias));
    }

    [Fact]
    public void SinPeriodoNoHayAntiguedad()
    {
        Assert.Null(AntiguedadLaboral.Describir(null, null));
    }
}
