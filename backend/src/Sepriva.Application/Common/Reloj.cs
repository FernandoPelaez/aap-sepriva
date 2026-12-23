namespace Sepriva.Application.Common;

public sealed class Reloj(TimeProvider clock)
{
    // Misma zona civil que la vista v_estado_laboral del SQL original.
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Mazatlan");
    public DateOnly Hoy => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zona).Date);
}
