using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Monetra.Domain.Exceptions;

namespace Monetra.Api.Middlewares;

/// <summary>Converte exceções em respostas ProblemDetails (RFC 9457).</summary>
public class ExceptionHandler(IProblemDetailsService problemDetails, ILogger<ExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (status, title, errors) = exception switch
        {
            ValidationException ve => (StatusCodes.Status400BadRequest, "Dados inválidos",
                ve.Errors.Select(e => e.ErrorMessage).Distinct().ToArray()),
            DomainException de => (StatusCodes.Status400BadRequest, "Operação inválida", [de.Message]),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Não autenticado", Array.Empty<string>()),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno", Array.Empty<string>())
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro não tratado em {Path}", httpContext.Request.Path);

        httpContext.Response.StatusCode = status;

        var details = new ProblemDetails { Status = status, Title = title, Instance = httpContext.Request.Path };
        if (errors.Length > 0)
            details.Extensions["errors"] = errors;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = details,
            Exception = exception
        });
    }
}
