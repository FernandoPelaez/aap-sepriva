using System.Text.RegularExpressions;

namespace Sepriva.Application.Common;

public static class Texto
{
    public static string? Opcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    public static string? Identificador(string? valor, string tipo)
    {
        if (Opcional(valor) is null) return null;
        var limpio = Regex.Replace(valor!, @"[\s-]", "").ToUpperInvariant();
        var patron = tipo switch
        {
            "CURP" => "^[A-Z]{4}[0-9]{6}[A-Z]{6}[A-Z0-9][0-9]$",
            "RFC" => "^[A-ZÑ&]{4}[0-9]{6}[A-Z0-9]{3}$",
            "NSS" => "^[0-9]{11}$",
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };
        if (!Regex.IsMatch(limpio, patron, RegexOptions.CultureInvariant))
            throw new ReglaException($"Revisa el formato del {tipo}.");
        return limpio;
    }

    public static string Buscar(string? texto)
    {
        var filtro = texto?.Trim().ToLowerInvariant() ?? "";
        if (filtro.Length > 200) throw new ReglaException("La búsqueda es demasiado larga.");
        return filtro;
    }
}
