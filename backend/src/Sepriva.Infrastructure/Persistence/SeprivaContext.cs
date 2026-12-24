using System.Data;

namespace Sepriva.Infrastructure.Persistence;

public sealed class SeprivaContext(DbContextOptions<SeprivaContext> options) : DbContext(options), IStore
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(SeprivaContext).Assembly);
        Mapping.ComunicacionMap.Configurar(builder);
    }

    public IQueryable<T> Query<T>() where T : class => Set<T>();
    public Task<T?> First<T>(IQueryable<T> query) => query.FirstOrDefaultAsync();
    public Task<List<T>> List<T>(IQueryable<T> query) => query.ToListAsync();
    public Task<int> Count<T>(IQueryable<T> query) => query.CountAsync();
    public Task<bool> Any<T>(IQueryable<T> query) => query.AnyAsync();
    void IStore.Add<T>(T item) => Set<T>().Add(item);
    void IStore.Remove(RolPermiso grant) => Set<RolPermiso>().Remove(grant);
    public async Task Flush() => await SaveChangesAsync();

    // Solo operaciones locales que pueden repetirse completas tras una carrera entre webhooks.
    public async Task<T> TransaccionIdempotente<T>(Func<Task<T>> operation)
    {
        for (var intento = 1; ; intento++)
        {
            ChangeTracker.Clear();
            try { return await Transaction(operation); }
            catch (Exception e) when (intento < 3 &&
                e.GetBaseException() is Npgsql.PostgresException { SqlState: "40001" or "40P01" or "23505" })
            {
                await Task.Delay(30 * intento);
            }
        }
    }

    public async Task<T> Transaction<T>(Func<Task<T>> operation)
    {
        await using var tx = await Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var result = await operation();
        await SaveChangesAsync();
        await tx.CommitAsync();
        return result;
    }
}
