using DispatchQueue.Contracts;
using DispatchQueue.Application.Claims;
using DispatchQueue.Repositories;

namespace DispatchQueue.Services;

public sealed class ClaimService(IClaimRepository claimRepository) : IClaimService
{
    public async Task<ServiceResult<ClaimResponse>> ClaimAsync(
        string? jobId,
        string? dispatcherId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jobId))
        {
            return new ServiceResult<ClaimResponse>(
                ServiceStatus.InvalidRequest,
                Message: "Job ID is required.",
                ErrorCode: "invalid_request");
        }

        if (string.IsNullOrWhiteSpace(dispatcherId))
        {
            return new ServiceResult<ClaimResponse>(
                ServiceStatus.InvalidRequest,
                Message: "dispatcherId is required.",
                ErrorCode: "invalid_request");
        }

        var result = await claimRepository.ClaimAsync(jobId, dispatcherId, cancellationToken);

        return result.Status switch
        {
            ClaimStatus.Claimed => new ServiceResult<ClaimResponse>(
                ServiceStatus.Success,
                new ClaimResponse("claimed", result.JobId, result.OwnerId, result.OwnerName)),
            ClaimStatus.AlreadyClaimed => new ServiceResult<ClaimResponse>(
                ServiceStatus.Success,
                new ClaimResponse("alreadyClaimed", result.JobId, result.OwnerId, result.OwnerName)),
            ClaimStatus.Conflict => new ServiceResult<ClaimResponse>(
                ServiceStatus.Conflict,
                Message: $"This job is already owned by {result.OwnerName ?? result.OwnerId}.",
                ErrorCode: "claim_conflict"),
            ClaimStatus.JobNotFound => new ServiceResult<ClaimResponse>(
                ServiceStatus.NotFound,
                Message: $"Job '{result.JobId}' does not exist.",
                ErrorCode: "job_not_found"),
            ClaimStatus.DispatcherNotFound => new ServiceResult<ClaimResponse>(
                ServiceStatus.NotFound,
                Message: $"Dispatcher '{dispatcherId}' does not exist.",
                ErrorCode: "dispatcher_not_found"),
            _ => throw new InvalidOperationException($"Unexpected claim status: {result.Status}.")
        };
    }
}
