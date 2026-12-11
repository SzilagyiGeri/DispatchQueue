namespace DispatchQueue.Contracts;

public sealed record DispatcherDto(string Id, string Name);
public sealed record JobDto(string Id, string Title, string? OwnerId, string? OwnerName);
