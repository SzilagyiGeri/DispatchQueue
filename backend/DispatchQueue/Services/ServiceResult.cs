namespace DispatchQueue.Services;

public enum ServiceStatus
{
    Success,
    InvalidRequest,
    NotFound,
    Conflict
}

public sealed record ServiceResult<T>(
    ServiceStatus Status,
    T? Data = default,
    string? Message = null,
    string? ErrorCode = null);
