using DispatchQueue.Contracts;
using DispatchQueue.Services;
using Microsoft.AspNetCore.Mvc;

namespace DispatchQueue.Controllers;

[ApiController]
[Route("api/jobs")]
public sealed class ClaimsController(IClaimService claimService) : ControllerBase
{
    public sealed record ClaimRequest(string? DispatcherId);

    [HttpPost("{id}/claim")]
    public async Task<IActionResult> Claim(
        string id,
        [FromBody] ClaimRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await claimService.ClaimAsync(id, request?.DispatcherId, cancellationToken);

        return result.Status switch
        {
            ServiceStatus.Success => Ok(result.Data),
            ServiceStatus.InvalidRequest => ApiProblemDetails.Create(
                StatusCodes.Status400BadRequest,
                result.ErrorCode ?? throw new InvalidOperationException("Missing error code for invalid claim request."),
                "Bad Request",
                result.Message),
            ServiceStatus.NotFound => ApiProblemDetails.Create(
                StatusCodes.Status404NotFound,
                result.ErrorCode ?? throw new InvalidOperationException("Missing error code for missing claim resource."),
                "Not Found",
                result.Message),
            ServiceStatus.Conflict => ApiProblemDetails.Create(
                StatusCodes.Status409Conflict,
                result.ErrorCode ?? throw new InvalidOperationException("Missing error code for claim conflict."),
                "Conflict",
                result.Message),
            _ => throw new InvalidOperationException($"Unexpected service status: {result.Status}.")
        };
    }
}
