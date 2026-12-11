using DispatchQueue.Contracts;

namespace DispatchQueue.Services;

public interface IClaimService
{
    Task<ServiceResult<ClaimResponse>> ClaimAsync(
        string? jobId,
        string? dispatcherId,
        CancellationToken cancellationToken = default);
}
