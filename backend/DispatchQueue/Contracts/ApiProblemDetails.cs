using Microsoft.AspNetCore.Mvc;

namespace DispatchQueue.Contracts;

public static class ApiProblemDetails
{
    public static ObjectResult Create(int statusCode, string code, string title, string? detail)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };
        problem.Extensions["code"] = code;

        return new ObjectResult(problem)
        {
            StatusCode = statusCode
        };
    }
}
