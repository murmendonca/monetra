using MediatR;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Push;

public class SavePushSubscriptionCommandHandler(
    ICurrentUserService currentUser,
    IPushSubscriptionRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SavePushSubscriptionCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SavePushSubscriptionCommand command, CancellationToken ct)
    {
        var existing = await repository.FindByEndpointAsync(command.Endpoint, ct);
        if (existing is null)
            await repository.AddAsync(new PushSubscription(currentUser.UserId, command.Endpoint, command.P256dh, command.Auth), ct);
        else
            existing.Update(currentUser.UserId, command.Endpoint, command.P256dh, command.Auth);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
