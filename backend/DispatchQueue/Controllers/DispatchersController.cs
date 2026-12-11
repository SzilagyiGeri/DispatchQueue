using DispatchQueue.Contracts;
using DispatchQueue.Services;
using Microsoft.AspNetCore.Mvc;

namespace DispatchQueue.Controllers;

[ApiController]
[Route("api/dispatchers")]
public sealed class DispatchersController(DispatchersService dispatchersService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DispatcherDto>>> Get(CancellationToken cancellationToken)
    {
        var result = await dispatchersService.GetAllAsync(cancellationToken);
        return Ok(result.Data);
    }
}
