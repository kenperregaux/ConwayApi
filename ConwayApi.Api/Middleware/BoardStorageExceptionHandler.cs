using ConwayApi.Repositories;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConwayApi.Api.Middleware;

internal sealed class BoardStorageExceptionHandler(ILogger<BoardStorageExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not BoardStorageException storageException)
        {
            return false;
        }

        var storageUnavailable = storageException is BoardStorageUnavailableException;
        var statusCode = storageUnavailable
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status500InternalServerError;
        var title = storageUnavailable
            ? "Board storage unavailable"
            : "Stored board data is invalid";
        var detail = storageUnavailable
            ? "The board could not be read or written because storage is unavailable."
            : "The stored board data could not be read.";

        logger.LogError(
            storageException,
            "Board storage failure handled with HTTP status code {StatusCode}.",
            statusCode);

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            },
            cancellationToken);

        return true;
    }
}
