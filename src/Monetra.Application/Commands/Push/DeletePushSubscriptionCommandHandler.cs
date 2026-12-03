using MediatR;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Push;

public class DeletePushSubscriptionCommandHandler(
    ICurrentUserService currentUser,
    IPushSubscriptionRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeletePushSubscriptionCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeletePushSubscriptionCommand command, CancellationToken ct)
    {
        // Só apaga o registro do próprio usuário; se não existir, já está desligado.
        var existing = await repository.FindByEndpointAsync(command.Endpoint, ct);
        if (existing is not null && existing.UserId == currentUser.UserId)
        {
            repository.Remove(existing);
            await unitOfWork.CommitAsync(ct);
        }

        return Result.Success(true);
    }
}
