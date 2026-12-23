namespace Sepriva.Application.Configuracion;

public record Respaldo(string Id, string Estado, DateTime? Inicio);
public interface IRespaldos
{
    Task<List<Respaldo>> Listar(CancellationToken ct);
    Task Iniciar(string id, CancellationToken ct);
    Task<Stream> Descargar(string id, CancellationToken ct);
}

public sealed class RespaldosService(IRespaldos aws, Auditoria audit, IStore db)
{
    public Task<List<Respaldo>> Listar(CancellationToken ct) => aws.Listar(ct);

    public async Task<string> Solicitar(CancellationToken ct)
    {
        var id = Guid.NewGuid().ToString("N");
        audit.Anotar("respaldo.solicitar", "respaldos", id);
        await db.Flush();
        await aws.Iniciar(id, ct);
        audit.Anotar("respaldo.iniciado", "respaldos", id);
        await db.Flush();
        return id;
    }

    public async Task<Stream> Descargar(Guid id, CancellationToken ct)
    {
        var key = id.ToString("N");
        audit.Anotar("respaldo.solicitar_descarga", "respaldos", key);
        await db.Flush();
        return await aws.Descargar(key, ct);
    }
}
