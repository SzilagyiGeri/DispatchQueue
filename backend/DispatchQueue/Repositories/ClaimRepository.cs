using DispatchQueue.Data;
using DispatchQueue.Application.Claims;
using Microsoft.EntityFrameworkCore;

namespace DispatchQueue.Repositories;

public sealed class ClaimRepository(AppDbContext db) : IClaimRepository
{
    public async Task<ClaimResult> ClaimAsync(
        string jobId,
        string dispatcherId,
        CancellationToken cancellationToken = default)
    {
        var job = await db.Jobs.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == jobId, cancellationToken);
        if (job is null)
        {
            return new ClaimResult(ClaimStatus.JobNotFound, jobId);
        }

        var dispatcher = await db.Dispatchers.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == dispatcherId, cancellationToken);
        if (dispatcher is null)
        {
            return new ClaimResult(ClaimStatus.DispatcherNotFound, jobId);
        }

        var updated = await db.Jobs
            .Where(candidate => candidate.Id == jobId && candidate.OwnerId == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(candidate => candidate.OwnerId, dispatcherId),
                cancellationToken);

        if (updated == 1)
        {
            return new ClaimResult(
                ClaimStatus.Claimed,
                jobId,
                dispatcher.Id,
                dispatcher.Name);
        }

        var current = await db.Jobs.AsNoTracking()
            .FirstAsync(candidate => candidate.Id == jobId, cancellationToken);

        if (current.OwnerId == dispatcherId)
        {
            return new ClaimResult(
                ClaimStatus.AlreadyClaimed,
                jobId,
                dispatcher.Id,
                dispatcher.Name);
        }

        var owner = await db.Dispatchers.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == current.OwnerId, cancellationToken);
        return new ClaimResult(
            ClaimStatus.Conflict,
            jobId,
            current.OwnerId,
            owner?.Name);
    }
}
