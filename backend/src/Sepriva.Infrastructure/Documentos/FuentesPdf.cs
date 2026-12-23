using PdfSharp.Fonts;

namespace Sepriva.Infrastructure.Documentos;

internal sealed class FuentesPdf : IFontResolver
{
    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) =>
        new(bold ? "Negrita" : "Normal");

    public byte[] GetFont(string faceName)
    {
        var negrita = faceName == "Negrita";
        var ruta = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
                negrita ? "arialbd.ttf" : "arial.ttf")
            : Path.Combine("/usr/share/fonts/truetype/dejavu",
                negrita ? "DejaVuSans-Bold.ttf" : "DejaVuSans.ttf");
        if (!File.Exists(ruta))
            throw new ReglaException("Faltan las fuentes del servidor para generar el PDF.", 503);
        return File.ReadAllBytes(ruta);
    }
}
