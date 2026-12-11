using DispatchQueue.Contracts;
using DispatchQueue.Repositories;

namespace DispatchQueue.Services;

public sealed class DispatchersService(IDispatcherRepository dispatcherRepository)
{
    public async Task<ServiceResult<IReadOnlyList<DispatcherDto>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var dispatchers = await dispatcherRepository.GetAllAsync(cancellationToken);
        var response = dispatchers
            .Select(dispatcher => new DispatcherDto(dispatcher.Id, dispatcher.Name))
            .ToList();

        return new ServiceResult<IReadOnlyList<DispatcherDto>>(ServiceStatus.Success, response);
    }
}
