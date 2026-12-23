using System.Text.Json;

namespace Sepriva.Application.Common;

public sealed class Auditoria(IStore store, IActor actor)
{
    public void Anotar(string accion, string entidad, object? id = null, object? detalle = null, long? usuario = null)
    {
        var autor = usuario ?? actor.Id;
        store.Add(new EventoAuditoria
        {
            Accion = accion,
            Entidad = entidad,
            EntidadId = id?.ToString(),
            UsuarioId = autor > 0 ? autor : null,
            Detalle = detalle is null ? null : JsonSerializer.Serialize(detalle)
        });
    }

    public async Task<Page<Evento>> Consultar(int pagina)
    {
        var rows = await store.Page(store.Query<EventoAuditoria>().OrderByDescending(e => e.Id), pagina);
        return new(rows.Items.Select(e => new Evento(e.Id, e.UsuarioId, e.Accion, e.Entidad, e.EntidadId,
            e.Fecha, e.Detalle)).ToList(), rows.Total, pagina, rows.Tamano);
    }
}

public sealed record Evento(long Id, long? UsuarioId, string Accion, string Entidad,
    string? EntidadId, DateTimeOffset Fecha, string? Detalle);
