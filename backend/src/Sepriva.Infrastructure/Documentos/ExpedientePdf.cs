using PdfSharp.Drawing;
using PdfSharp.Fonts;
using Sepriva.Application.Personal;
using static Sepriva.Infrastructure.Documentos.HojaCarta;

namespace Sepriva.Infrastructure.Documentos;

internal sealed class ExpedientePdf : IExpedientePdf
{
    // El texto histórico importado puede superar los límites de las capturas actuales.
    private const int LineasPorBloque = 28;

    static ExpedientePdf() => GlobalFontSettings.FontResolver = new FuentesPdf();

    public byte[] Generar(Expediente expediente, DateOnly fecha, string empresa, Stream? logotipo, Stream? fotografia)
    {
        using var emblema = typeof(ExpedientePdf).Assembly.GetManifestResourceStream(
            "Sepriva.Infrastructure.Documentos.emblema.png");
        using var logo = XImage.FromStream(logotipo ?? emblema!);
        using var foto = fotografia is null ? null : XImage.FromStream(fotografia);
        using var hoja = new HojaCarta(empresa, fecha, logo);
        const string descripcion = "Documento que contiene la información personal y laboral del trabajador " +
            "registrada en el sistema Sepriva Gestión.";
        foreach (var linea in hoja.Envolver(descripcion, hoja.Normal, Ancho - 90))
        {
            hoja.Texto(linea, hoja.Normal, Gris, Margen, hoja.Y);
            hoja.Y += 14;
        }
        hoja.Y += 12;
        Personales(hoja, expediente, foto);
        Laborales(hoja, expediente);
        Historial(hoja, expediente.Historial);
        return hoja.Finalizar();
    }

    private static string Fecha(DateOnly? dia) => dia?.ToString("dd/MM/yyyy") ?? "—";

    private static void Personales(HojaCarta hoja, Expediente e, XImage? foto)
    {
        var datos = e.Datos;
        hoja.Franja("Información personal");
        var ancho = foto == null ? Ancho : Ancho - 106;
        if (foto != null) hoja.Dibujar(foto, Margen + ancho + 8, hoja.Y + 10, 90, 118);
        Campos(hoja, ancho, ("Nombre completo", datos.NombreCompleto));
        Campos(hoja, ancho, ("Número de empleado", e.NumeroEmpleado), ("ID", e.Id.ToString()));
        Campos(hoja, ancho, ("CURP", datos.Curp), ("RFC", datos.Rfc));
        Campos(hoja, Ancho, ("NSS", datos.Nss), ("Fecha de nacimiento", Fecha(datos.FechaNacimiento)),
            ("Teléfono", datos.Telefono));
        Campos(hoja, Ancho, ("Contacto de emergencia", datos.ContactoEmergencia));
        Campos(hoja, Ancho, ("Domicilio", datos.Domicilio));
    }

    private static void Laborales(HojaCarta hoja, Expediente e)
    {
        hoja.Y += 14;
        if (!hoja.Cabe(132)) hoja.NuevaPagina();
        hoja.Franja("Información laboral");
        Campos(hoja, Ancho, ("Estado laboral", e.Activo ? "Activo" : "Inactivo"),
            ("Ingreso original", Fecha(e.FechaIngresoOriginal)), ("Último reingreso", Fecha(e.FechaReingreso)));
        Campos(hoja, Ancho, ("Antigüedad laboral", e.Antiguedad));
    }

    private static void Campos(HojaCarta hoja, int ancho, params (string Etiqueta, string? Valor)[] campos)
    {
        var columna = ancho / campos.Length;
        var textos = campos.Select(c => hoja.Envolver(c.Valor, hoja.Normal, columna - 16)).ToArray();
        var total = textos.Max(t => t.Count);
        for (var inicio = 0; inicio < total; inicio += LineasPorBloque)
        {
            var alto = 30 + Math.Min(total - inicio, LineasPorBloque) * 14;
            if (!hoja.Cabe(alto)) hoja.NuevaPagina();
            for (var i = 0; i < campos.Length; i++)
            {
                var x = Margen + columna * i + 8;
                var etiqueta = campos[i].Etiqueta + (inicio == 0 ? "" : " (continuación)");
                hoja.Texto(etiqueta, hoja.Etiqueta, Gris, x, hoja.Y + 7);
                var y = hoja.Y + 21;
                foreach (var linea in textos[i].Skip(inicio).Take(LineasPorBloque))
                {
                    hoja.Texto(linea, hoja.Normal, Marino, x, y);
                    y += 14;
                }
            }
            hoja.Y += alto;
            hoja.Regla(ancho);
        }
    }

    private static void EncabezadoHistorial(HojaCarta hoja)
    {
        hoja.Franja("Historial laboral");
        hoja.Sombrear(24);
        hoja.Texto("Movimiento", hoja.Etiqueta, Gris, Margen + 8, hoja.Y + 6);
        hoja.Texto("Ingreso", hoja.Etiqueta, Gris, Margen + 108, hoja.Y + 6);
        hoja.Texto("Baja", hoja.Etiqueta, Gris, Margen + 198, hoja.Y + 6);
        hoja.Texto("Motivo de baja", hoja.Etiqueta, Gris, Margen + 288, hoja.Y + 6);
        hoja.Y += 24;
    }

    private static void Historial(HojaCarta hoja, List<Periodo> periodos)
    {
        hoja.Y += 14;
        var encabezado = true;
        if (periodos.Count == 0)
        {
            if (!hoja.Cabe(74)) hoja.NuevaPagina();
            EncabezadoHistorial(hoja);
            hoja.Texto("Sin periodos registrados.", hoja.Normal, Gris, Margen + 8, hoja.Y + 5);
        }

        foreach (var periodo in periodos)
        {
            var continuacion = false;
            foreach (var lineas in hoja.Envolver(periodo.MotivoBaja, hoja.Normal, 244).Chunk(LineasPorBloque))
            {
                var alto = lineas.Length * 14 + 10;
                if (!hoja.Cabe(alto + (encabezado ? 50 : 0)))
                {
                    hoja.NuevaPagina();
                    encabezado = true;
                }
                if (encabezado) EncabezadoHistorial(hoja);
                encabezado = false;

                var y = hoja.Y + 5;
                var tipo = periodo.TipoIngreso == TipoIngreso.Ingreso ? "Alta" : "Reingreso";
                hoja.Texto(continuacion ? "Continuación" : tipo, hoja.Normal, Marino, Margen + 8, y);
                hoja.Texto(Fecha(periodo.FechaIngreso), hoja.Normal, Marino, Margen + 108, y);
                hoja.Texto(Fecha(periodo.FechaBaja), hoja.Normal, Marino, Margen + 198, y);
                foreach (var linea in lineas)
                {
                    hoja.Texto(linea, hoja.Normal, Marino, Margen + 288, y);
                    y += 14;
                }
                hoja.Y += alto;
                hoja.Regla();
                continuacion = true;
            }
        }
    }
}
