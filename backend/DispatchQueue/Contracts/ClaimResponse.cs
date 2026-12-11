namespace DispatchQueue.Contracts;

public sealed record ClaimResponse(
    string Outcome,
    string JobId,
    string? OwnerId = null,
    string? OwnerName = null,
    string? Message = null);
