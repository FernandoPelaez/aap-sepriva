namespace Sepriva.Application.Common;

public interface IStore
{
    IQueryable<T> Query<T>() where T : class;
    Task<T?> First<T>(IQueryable<T> query);
    Task<List<T>> List<T>(IQueryable<T> query);
    Task<int> Count<T>(IQueryable<T> query);
    Task<bool> Any<T>(IQueryable<T> query);
    void Add<T>(T item) where T : class;
    void Remove(RolPermiso grant);
    Task Flush();
    Task<T> TransaccionIdempotente<T>(Func<Task<T>> operation);
    Task<T> Transaction<T>(Func<Task<T>> operation);
}

public interface IActor
{
    long Id { get; }
    bool Allows(string permission);
}

public sealed record Page<T>(List<T> Items, int Total, int Pagina, int Tamano);

public static class Paging
{
    public static async Task<Page<T>> Page<T>(this IStore store, IOrderedQueryable<T> query, int page, int size = 25)
    {
        if (page is < 1 or > 1000000)
            throw new ReglaException("Número de página incorrecto.");
        var total = await store.Count(query);
        return new(await store.List(query.Skip((page - 1) * size).Take(size)), total, page, size);
    }
}
