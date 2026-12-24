using System.Text.RegularExpressions;

namespace Sepriva.Infrastructure.WhatsApp;

public sealed class OpcionesMeta
{
    public string NumeroId { get; set; } = "";
    public string CuentaId { get; set; } = "";
    public string Token { get; set; } = "";
    public string Verificacion { get; set; } = "";
    public string Secreto { get; set; } = "";
    public string Version { get; set; } = "";
    public string Plantilla { get; set; } = "";
    public string PlantillaPdf { get; set; } = "";
    public string Idioma { get; set; } = "";

    public bool Configurada => Regex.IsMatch(NumeroId, "^[0-9]{1,40}$") && Regex.IsMatch(CuentaId, "^[0-9]{1,40}$")
        && Regex.IsMatch(Version, @"^v[1-9][0-9]?\.0$") &&
        new[] { Token, Secreto, Verificacion }.All(v => !string.IsNullOrWhiteSpace(v) && !v.Any(char.IsControl));
}
