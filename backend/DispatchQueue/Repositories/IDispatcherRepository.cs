using DispatchQueue.Models;

namespace DispatchQueue.Repositories;

public interface IDispatcherRepository
{
    Task<IReadOnlyList<Dispatcher>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string dispatcherId, CancellationToken cancellationToken = default);
}
