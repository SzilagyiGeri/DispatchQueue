namespace DispatchQueue.Application.Claims;

public enum ClaimStatus
{
    Claimed,
    AlreadyClaimed,
    Conflict,
    JobNotFound,
    DispatcherNotFound
}

public sealed record ClaimResult(
    ClaimStatus Status,
    string JobId,
    string? OwnerId = null,
    string? OwnerName = null);
