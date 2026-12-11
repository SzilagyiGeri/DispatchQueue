using DispatchQueue.Contracts;
using DispatchQueue.Services;
using Microsoft.AspNetCore.Mvc;

namespace DispatchQueue.Controllers;

[ApiController]
[Route("api/jobs")]
public sealed class JobsController(JobsService jobsService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<JobDto>>> Get(CancellationToken cancellationToken)
    {
        var result = await jobsService.GetAllAsync(cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("available")]
    public async Task<ActionResult<IEnumerable<JobDto>>> GetAvailable(CancellationToken cancellationToken)
    {
        var result = await jobsService.GetAvailableAsync(cancellationToken);
        return Ok(result.Data);
    }

    [HttpGet("claimed/{dispatcherId}")]
    public async Task<IActionResult> GetClaimed(string dispatcherId, CancellationToken cancellationToken)
    {
        var result = await jobsService.GetClaimedAsync(dispatcherId, cancellationToken);
        return result.Status switch
        {
            ServiceStatus.Success => Ok(result.Data),
            ServiceStatus.InvalidRequest => ApiProblemDetails.Create(
                StatusCodes.Status400BadRequest,
                result.ErrorCode ?? throw new InvalidOperationException("Missing error code for invalid claimed-jobs request."),
                "Bad Request",
                result.Message),
            ServiceStatus.NotFound => ApiProblemDetails.Create(
                StatusCodes.Status404NotFound,
                result.ErrorCode ?? throw new InvalidOperationException("Missing error code for missing dispatcher."),
                "Not Found",
                result.Message),
            _ => throw new InvalidOperationException($"Unexpected service status: {result.Status}.")
        };
    }
}
