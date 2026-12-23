using Microsoft.Extensions.DependencyInjection;
using PdfSharp.Pdf.IO;
using Sepriva.Application.Personal;
using Sepriva.Domain.Enums;

namespace Sepriva.IntegrationTests;

public sealed class ExpedientePdfTests
{
    [Fact]
    public async Task AbreExpedienteConTextoHistoricoEnVariasPaginasCarta()
    {
        await using var entorno = new Entorno();
        var generador = entorno.Services.GetRequiredService<IExpedientePdf>();
        var fecha = new DateOnly(2025, 1, 1);
        var datos = new DatosPersonales("Persona de prueba", null, "XÑXX000101ZZZ", null, null,
            new string('Á', 3800), null, null);
        var historial = Enumerable.Range(1, 32).Select(i => new Periodo(i, TipoIngreso.Reingreso,
            fecha.AddMonths(-i), fecha.AddMonths(-i).AddDays(5), i == 1 ? new string('Ñ', 2100) : "Prueba")).ToList();
        var expediente = new Expediente(1, "001", datos, false, false, 5, null, fecha.AddMonths(-1), historial);

        using var bytes = new MemoryStream(generador.Generar(expediente, fecha, "Sepriva", null, null));
        using var pdf = PdfReader.Open(bytes, PdfDocumentOpenMode.Import);
        Assert.True(pdf.PageCount > 2);
        foreach (var pagina in pdf.Pages)
        {
            Assert.Equal(612, pagina.Width.Point, 2);
            Assert.Equal(792, pagina.Height.Point, 2);
        }
    }
}
