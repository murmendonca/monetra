using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Push;
using Monetra.Domain.Contracts.Services;

namespace Monetra.Api.Controllers;

[Route("api/v1/push")]
public class PushController(IMediator mediator, IPushSender sender) : BaseController
{
    /// <summary>Chave pública para o navegador se inscrever; nula quando os avisos não estão configurados no servidor.</summary>
    [HttpGet("config")]
    public IActionResult GetConfig() => Ok(new { publicKey = sender.PublicKey });

    /// <summary>Liga os avisos de vencimento neste aparelho.</summary>
    [HttpPut("subscription")]
    public async Task<IActionResult> SaveAsync([FromBody] SavePushSubscriptionCommand command, CancellationToken ct)
        => HandleNoContent(await mediator.Send(command, ct));

    /// <summary>Desliga os avisos neste aparelho.</summary>
    [HttpPost("subscription/delete")]
    public async Task<IActionResult> DeleteAsync([FromBody] DeletePushSubscriptionCommand command, CancellationToken ct)
        => HandleNoContent(await mediator.Send(command, ct));
}
