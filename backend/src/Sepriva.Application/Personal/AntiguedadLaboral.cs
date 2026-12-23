namespace Sepriva.Application.Personal;

public static class AntiguedadLaboral
{
    // La vista ya limita los días al último periodo, con la fecha civil de Mazatlán.
    public static string? Describir(DateOnly? ingreso, int? diasTranscurridos)
    {
        if (ingreso is not { } inicio || diasTranscurridos is not { } dias)
        {
            return null;
        }

        var fin = inicio.AddDays(dias);
        var meses = (fin.Year - inicio.Year) * 12 + fin.Month - inicio.Month;

        // Anclar cada aniversario al ingreso evita que febrero desplace los meses siguientes.
        if (inicio.AddMonths(meses) > fin)
        {
            meses--;
        }

        var partes = new List<string>();
        if (meses > 0)
        {
            Agregar(partes, meses / 12, "año", "años");
            Agregar(partes, meses % 12, "mes", "meses");
            dias = fin.DayNumber - inicio.AddMonths(meses).DayNumber;
        }
        else
        {
            Agregar(partes, dias / 15, "quincena", "quincenas");
            dias %= 15;
            Agregar(partes, dias / 7, "semana", "semanas");
            dias %= 7;
        }

        Agregar(partes, dias, "día", "días");
        return partes.Count switch
        {
            0 => "0 días",
            1 => partes[0],
            _ => string.Join(", ", partes.Take(partes.Count - 1)) + " y " + partes[^1]
        };
    }

    private static void Agregar(List<string> partes, int cantidad, string singular, string plural)
    {
        if (cantidad > 0)
        {
            partes.Add($"{cantidad} {(cantidad == 1 ? singular : plural)}");
        }
    }
}
