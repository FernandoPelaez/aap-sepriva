namespace Sepriva.Domain.Rules;

public sealed class ReglaException(string message, int status = 422) : Exception(message)
{
    public int Status { get; } = status;
    public static ReglaException NoExiste() => new("El registro solicitado no existe.", 404);
    public static ReglaException Conflicto(string mensaje) => new(mensaje, 409);
}
