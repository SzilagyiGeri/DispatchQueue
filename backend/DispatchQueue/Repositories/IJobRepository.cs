using DispatchQueue.Models;

namespace DispatchQueue.Repositories;

public interface IJobRepository
{
    Task<IReadOnlyList<Job>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Job>> GetAvailableAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Job>> GetClaimedAsync(string dispatcherId, CancellationToken cancellationToken = default);
}
