using MediatR;
using Monetra.Domain.Models;

namespace Monetra.Application.Common;

public abstract class BaseCommand<TResponse> : IRequest<Result<TResponse>>;
