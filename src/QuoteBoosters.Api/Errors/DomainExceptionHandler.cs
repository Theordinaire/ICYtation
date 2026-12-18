using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuoteBoosters.Core.Exceptions;

namespace QuoteBoosters.Api.Errors;

/// <summary>Traduit les erreurs métier en réponses ProblemDetails (RFC 7807).</summary>
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetails, ILogger<DomainExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var problem = exception switch
        {
            DomainException domain => FromDomain(domain),
            DbUpdateConcurrencyException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflit de mise à jour",
                Detail = "Vos données ont été modifiées par une autre requête au même moment. Réessayez.",
                Extensions = { ["code"] = "concurrency-conflict" },
            },
            DbUpdateException { InnerException: Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation } }
                => new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflit",
                    Detail = "Cette valeur existe déjà (par exemple un pseudo déjà pris).",
                    Extensions = { ["code"] = "unique-violation" },
                },
            UnauthorizedAccessException => new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Non authentifié",
                Detail = exception.Message,
                Extensions = { ["code"] = "unauthorized" },
            },
            _ => null,
        };

        if (problem is null) return false; // laissé au gestionnaire par défaut (500)

        logger.LogInformation("Erreur métier {Code} : {Message}", problem.Extensions["code"], exception.Message);
        context.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails FromDomain(DomainException ex)
    {
        var problem = new ProblemDetails
        {
            Status = ex switch
            {
                NotFoundException => StatusCodes.Status404NotFound,
                InvalidCredentialsException => StatusCodes.Status401Unauthorized,
                ValidationException or InvalidSellQuantityException => StatusCodes.Status400BadRequest,
                InsufficientCoinsException or DailyRewardNotAvailableException
                    or UsernameTakenException or NoQuotesAvailableException => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest,
            },
            Title = ex.Title,
            Detail = ex.Message,
        };
        problem.Extensions["code"] = ex.Code;

        switch (ex)
        {
            case InsufficientCoinsException coins:
                problem.Extensions["required"] = coins.Required;
                problem.Extensions["available"] = coins.Available;
                break;
            case DailyRewardNotAvailableException daily:
                problem.Extensions["nextAvailableAt"] = daily.NextAvailableAt;
                break;
        }
        return problem;
    }
}
