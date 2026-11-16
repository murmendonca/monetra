using MediatR;
using Monetra.Domain.Models;

namespace Monetra.Application.Common;

public abstract class BaseQuery<TResponse> : IRequest<Result<TResponse>>;
