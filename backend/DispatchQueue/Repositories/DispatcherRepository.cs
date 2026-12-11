using DispatchQueue.Data;
using DispatchQueue.Models;
using Microsoft.EntityFrameworkCore;

namespace DispatchQueue.Repositories;

public sealed class DispatcherRepository(AppDbContext db) : IDispatcherRepository
{
    public async Task<IReadOnlyList<Dispatcher>> GetAllAsync(CancellationToken cancellationToken = default)
        => await db.Dispatchers
            .AsNoTracking()
            .OrderBy(dispatcher => dispatcher.Id)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(string dispatcherId, CancellationToken cancellationToken = default)
        => db.Dispatchers.AnyAsync(dispatcher => dispatcher.Id == dispatcherId, cancellationToken);
}
