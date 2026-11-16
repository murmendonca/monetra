using Microsoft.AspNetCore.Mvc;
using Monetra.Domain.Models;

namespace Monetra.Api.Controllers;

[ApiController]
public abstract class BaseController : ControllerBase
{
    protected IActionResult HandleResult<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result);

    protected IActionResult HandleNoContent(Result result) =>
        result.IsSuccess ? NoContent() : Problem(result);

    protected IActionResult HandleCreated<T>(Result<T> result, string location) =>
        result.IsSuccess ? Created(location, result.Value) : Problem(result);

    private ObjectResult Problem(Result result)
    {
        var (status, title) = result.ErrorType switch
        {
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Não encontrado"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Acesso negado"),
            _ => (StatusCodes.Status400BadRequest, "Operação inválida")
        };

        var details = new ProblemDetails { Status = status, Title = title, Instance = Request.Path };
        details.Extensions["errors"] = result.Errors;

        return new ObjectResult(details) { StatusCode = status };
    }
}
