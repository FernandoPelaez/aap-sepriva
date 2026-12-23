using Sepriva.Domain.Enums;
using Sepriva.Domain.Models;

namespace Sepriva.Domain.Rules;

public static class HistorialLaboral
{
    public static PeriodoLaboral Abrir(long empleadoId, DateOnly fecha, DateOnly hoy, PeriodoLaboral? ultimo)
    {
        ValidarFecha(fecha, hoy);
        if (ultimo is not null && (ultimo.FechaBaja is null || fecha <= ultimo.FechaBaja))
            throw ReglaException.Conflicto("El reingreso debe ser posterior a la última baja.");

        return new PeriodoLaboral
        {
            EmpleadoId = empleadoId,
            FechaIngreso = fecha,
            TipoIngreso = ultimo is null ? TipoIngreso.Ingreso : TipoIngreso.Reingreso
        };
    }

    public static void Cerrar(PeriodoLaboral periodo, DateOnly fecha, DateOnly hoy, string? motivo)
    {
        ValidarFecha(fecha, hoy);
        if (periodo.FechaBaja.HasValue)
            throw ReglaException.Conflicto("El periodo laboral ya está cerrado.");
        if (fecha < periodo.FechaIngreso)
            throw new ReglaException("La baja no puede ser anterior al ingreso.");

        periodo.FechaBaja = fecha;
        periodo.MotivoBaja = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
    }

    public static void ValidarFecha(DateOnly fecha, DateOnly hoy)
    {
        if (fecha == default || fecha > hoy)
            throw new ReglaException("Se requiere una fecha válida, como máximo la de hoy.");
    }
}
