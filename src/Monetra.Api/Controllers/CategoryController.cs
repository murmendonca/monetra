using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Categories;
using Monetra.Application.Queries.Categories;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/categories")]
public class CategoryController(IMediator mediator) : BaseController
{
    /// <summary>Lista as categorias do espaço, em ordem alfabética.</summary>
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListCategoriesQuery { WorkspaceId = workspaceId }, ct));

    /// <summary>Cria uma categoria.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromRoute] int workspaceId, [FromBody] CreateCategoryCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{workspaceId}/categories/{result.Value?.Id}");
    }

    /// <summary>Renomeia, ativa ou desativa a categoria.</summary>
    [HttpPut("{categoryId:int}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] int workspaceId, [FromRoute] int categoryId, [FromBody] UpdateCategoryCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.CategoryId = categoryId;
        return HandleResult(await mediator.Send(command, ct));
    }
}
