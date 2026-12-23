using Sepriva.Application.Configuracion;

namespace Sepriva.Application.Personal;

public interface IExpedientePdf
{
    byte[] Generar(Expediente expediente, DateOnly fecha, string empresa, Stream? logotipo, Stream? fotografia);
}

public sealed class DescargaExpediente(PersonalService personal, IStore db, ImagenesService imagenes,
    IExpedientePdf pdf, Reloj reloj, Auditoria auditoria)
{
    public async Task<(byte[] Contenido, string Nombre)> Descargar(long id)
    {
        var expediente = await personal.Consultar(id);
        var empresa = await db.First(db.Query<Empresa>());
        using var logo = empresa?.Logotipo is null ? null : await Imagen(null);
        using var foto = expediente.TieneFoto ? await Imagen(id) : null;
        var contenido = pdf.Generar(expediente, reloj.Hoy, empresa?.Nombre ?? "Sepriva", logo, foto);

        auditoria.Anotar("expediente.descargar", "empleados", id);
        await db.Flush();
        var numero = expediente.NumeroEmpleado;
        if (!numero.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            numero = id.ToString();
        return (contenido, $"Expediente_Empleado_{numero}.pdf");
    }

    private async Task<Stream?> Imagen(long? empleado)
    {
        try { return await imagenes.Leer(empleado); }
        catch (ReglaException ex) when (ex.Status == 404) { return null; }
    }
}
