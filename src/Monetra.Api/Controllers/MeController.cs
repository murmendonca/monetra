using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Profiles;

namespace Monetra.Api.Controllers;

[Route("api/v1/me")]
public class MeController(IMediator mediator) : BaseController
{
    /// <summary>Dados do usuário logado; no primeiro acesso cria o perfil e o espaço "Pessoal".</summary>
    [HttpGet]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
        => HandleResult(await mediator.Send(new SyncCurrentProfileCommand(), ct));
}
