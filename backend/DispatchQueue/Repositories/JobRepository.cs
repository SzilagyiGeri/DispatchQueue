using DispatchQueue.Data;
using DispatchQueue.Models;
using Microsoft.EntityFrameworkCore;

namespace DispatchQueue.Repositories;

public sealed class JobRepository(AppDbContext db) : IJobRepository
{
    public Task<IReadOnlyList<Job>> GetAllAsync(CancellationToken cancellationToken = default)
        => GetJobsAsync(job => true, cancellationToken);

    public Task<IReadOnlyList<Job>> GetAvailableAsync(CancellationToken cancellationToken = default)
        => GetJobsAsync(job => job.OwnerId == null, cancellationToken);

    public Task<IReadOnlyList<Job>> GetClaimedAsync(
        string dispatcherId,
        CancellationToken cancellationToken = default)
        => GetJobsAsync(job => job.OwnerId == dispatcherId, cancellationToken);

    private async Task<IReadOnlyList<Job>> GetJobsAsync(
        System.Linq.Expressions.Expression<Func<Job, bool>> predicate,
        CancellationToken cancellationToken)
        => await db.Jobs
            .AsNoTracking()
            .Include(job => job.Owner)
            .Where(predicate)
            .OrderBy(job => job.Id)
            .ToListAsync(cancellationToken);
}
