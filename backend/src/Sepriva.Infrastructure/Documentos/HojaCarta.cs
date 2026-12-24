using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Sepriva.Infrastructure.Documentos;

internal sealed class HojaCarta : IDisposable
{
    public const int Margen = 36, Ancho = 540;
    public static readonly XSolidBrush Marino = new(XColor.FromArgb(11, 45, 82));
    public static readonly XSolidBrush Azul = new(XColor.FromArgb(29, 78, 175));
    public static readonly XSolidBrush Gris = new(XColor.FromArgb(68, 88, 111));
    public static readonly XSolidBrush Fondo = new(XColor.FromArgb(239, 244, 251));
    public static readonly XPen Linea = new(XColor.FromArgb(201, 214, 229), 0.6);
    public readonly XFont Normal = new("Sepriva", 10);
    public readonly XFont Etiqueta = new("Sepriva", 8.5, XFontStyleEx.Bold);
    public readonly XFont Subtitulo = new("Sepriva", 11, XFontStyleEx.Bold);

    private readonly PdfDocument documento = new();
    static HojaCarta() => PdfSharp.Fonts.GlobalFontSettings.FontResolver = new FuentesPdf();
    private readonly DateOnly fecha;
    private readonly XImage logo;
    private XGraphics grafico = null!;
    public int Y { get; set; }

    public HojaCarta(string titulo, DateOnly fecha, XImage logo)
    {
        this.fecha = fecha;
        this.logo = logo;
        documento.Info.Title = titulo;
        NuevaPagina();
    }

    public bool Cabe(int alto) => Y + alto <= 728;

    public void NuevaPagina()
    {
        grafico?.Dispose();
        var pagina = documento.AddPage();
        pagina.Size = PdfSharp.PageSize.Letter;
        grafico = XGraphics.FromPdfPage(pagina);
        Dibujar(logo, Margen, 31, 50, 54);
        var marca = new XFont("Sepriva", 13, XFontStyleEx.Bold);
        Y = 30;
        foreach (var linea in Envolver("SEPRIVA SEGURIDAD PRIVADA", marca, 342))
        {
            Texto(linea, marca, Azul, 98, Y);
            Y += 17;
        }
        var titulo = new XFont("Sepriva", documento.Info.Title.Length > 25 ? 14 : 18, XFontStyleEx.Bold);
        foreach (var linea in Envolver(documento.Info.Title, titulo, 346))
        {
            Texto(linea, titulo, Marino, 98, Y + 2);
            Y += 22;
        }
        Texto("Fecha de generación", Etiqueta, Gris, 454, 38);
        Texto($"{fecha:dd/MM/yyyy}", Subtitulo, Marino, 454, 54);
        Y = Math.Max(94, Y + 16);
        Regla();
        Y += 12;
    }

    public void Texto(string valor, XFont fuente, XBrush color, int x, int y) =>
        grafico.DrawString(valor, fuente, color, x, y, XStringFormats.TopLeft);

    public void Regla(int ancho = Ancho) => grafico.DrawLine(Linea, Margen, Y, Margen + ancho, Y);

    public void Franja(string titulo)
    {
        grafico.DrawRectangle(Marino, Margen, Y, Ancho, 26);
        Texto(titulo, Subtitulo, XBrushes.White, Margen + 9, Y + 5);
        Y += 26;
    }

    public void Sombrear(int alto) => grafico.DrawRectangle(Fondo, Margen, Y, Ancho, alto);

    public void Dibujar(XImage imagen, int x, int y, int ancho, int alto)
    {
        var escala = Math.Min((double)ancho / imagen.PixelWidth, (double)alto / imagen.PixelHeight);
        var w = imagen.PixelWidth * escala;
        var h = imagen.PixelHeight * escala;
        grafico.DrawImage(imagen, x + (ancho - w) / 2, y + (alto - h) / 2, w, h);
    }

    // Un identificador largo sin espacios también debe caber en su columna.
    public List<string> Envolver(string? valor, XFont fuente, int ancho)
    {
        if (string.IsNullOrWhiteSpace(valor)) return ["—"];
        var lineas = new List<string>();
        var linea = "";
        foreach (var palabra in valor.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var intento = linea.Length == 0 ? palabra : linea + " " + palabra;
            if (grafico.MeasureString(intento, fuente).Width <= ancho)
            {
                linea = intento;
                continue;
            }

            if (linea.Length > 0) lineas.Add(linea);
            linea = "";
            var letras = StringInfo.GetTextElementEnumerator(palabra);
            while (letras.MoveNext())
            {
                var letra = letras.GetTextElement();
                if (grafico.MeasureString(linea + letra, fuente).Width > ancho)
                {
                    lineas.Add(linea);
                    linea = "";
                }
                linea += letra;
            }
        }
        lineas.Add(linea);
        return lineas;
    }

    public byte[] Finalizar()
    {
        grafico.Dispose();
        for (var i = 0; i < documento.PageCount; i++)
        {
            using var pie = XGraphics.FromPdfPage(documento.Pages[i]);
            pie.DrawLine(Linea, Margen, 742, Margen + Ancho, 742);
            pie.DrawString("Sepriva   /   Documento confidencial", Etiqueta, Gris, Margen, 759);
            pie.DrawString($"Página {i + 1} de {documento.PageCount}", Etiqueta, Gris,
                Margen + Ancho, 759, XStringFormats.BaseLineRight);
        }
        using var salida = new MemoryStream();
        documento.Save(salida, false);
        return salida.ToArray();
    }

    public void Dispose()
    {
        grafico.Dispose();
        documento.Dispose();
    }
}
