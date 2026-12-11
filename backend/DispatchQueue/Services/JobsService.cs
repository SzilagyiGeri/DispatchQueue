using DispatchQueue.Contracts;
using DispatchQueue.Repositories;

namespace DispatchQueue.Services;

public sealed class JobsService(IJobRepository jobRepository, IDispatcherRepository dispatcherRepository)
{
    public Task<ServiceResult<IReadOnlyList<JobDto>>> GetAllAsync(CancellationToken cancellationToken = default)
        => GetJobsAsync(jobRepository.GetAllAsync(cancellationToken));

    public Task<ServiceResult<IReadOnlyList<JobDto>>> GetAvailableAsync(CancellationToken cancellationToken = default)
        => GetJobsAsync(jobRepository.GetAvailableAsync(cancellationToken));

    public async Task<ServiceResult<IReadOnlyList<JobDto>>> GetClaimedAsync(
        string? dispatcherId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dispatcherId))
        {
            return new ServiceResult<IReadOnlyList<JobDto>>(
                ServiceStatus.InvalidRequest,
                Message: "dispatcherId is required.",
                ErrorCode: "invalid_request");
        }

        if (!await dispatcherRepository.ExistsAsync(dispatcherId, cancellationToken))
        {
            return new ServiceResult<IReadOnlyList<JobDto>>(
                ServiceStatus.NotFound,
                Message: $"Dispatcher '{dispatcherId}' does not exist.",
                ErrorCode: "dispatcher_not_found");
        }

        return await GetJobsAsync(jobRepository.GetClaimedAsync(dispatcherId, cancellationToken));
    }

    private static async Task<ServiceResult<IReadOnlyList<JobDto>>> GetJobsAsync(
        Task<IReadOnlyList<Models.Job>> jobsTask)
    {
        var jobs = await jobsTask;
        var response = jobs
            .Select(job => new JobDto(job.Id, job.Title, job.OwnerId, job.Owner?.Name))
            .ToList();

        return new ServiceResult<IReadOnlyList<JobDto>>(ServiceStatus.Success, response);
    }
}
