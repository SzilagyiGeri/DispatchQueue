using DispatchQueue.Application.Claims;

namespace DispatchQueue.Repositories;

public interface IClaimRepository
{
    Task<ClaimResult> ClaimAsync(string jobId, string dispatcherId, CancellationToken cancellationToken = default);
}
