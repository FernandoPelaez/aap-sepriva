using System.Data;

namespace Sepriva.Infrastructure.Persistence;

public sealed class SeprivaContext(DbContextOptions<SeprivaContext> options) : DbContext(options), IStore
{
    protected override void OnModelCreating(ModelBuilder builder) =>
        builder.ApplyConfigurationsFromAssembly(typeof(SeprivaContext).Assembly);

    public IQueryable<T> Query<T>() where T : class => Set<T>();
    public Task<T?> First<T>(IQueryable<T> query) => query.FirstOrDefaultAsync();
    public Task<List<T>> List<T>(IQueryable<T> query) => query.ToListAsync();
    public Task<int> Count<T>(IQueryable<T> query) => query.CountAsync();
    public Task<bool> Any<T>(IQueryable<T> query) => query.AnyAsync();
    void IStore.Add<T>(T item) => Set<T>().Add(item);
    void IStore.Remove(RolPermiso grant) => Set<RolPermiso>().Remove(grant);
    public async Task Flush() => await SaveChangesAsync();

    public async Task<T> Transaction<T>(Func<Task<T>> operation)
    {
        await using var tx = await Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var result = await operation();
        await SaveChangesAsync();
        await tx.CommitAsync();
        return result;
    }
}
